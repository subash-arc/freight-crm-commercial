using Trident.Crm.Business.Approval;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Events;
using Trident.Crm.Business.Lifecycle;
using Trident.Crm.Business.Pricing;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Parties;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Business.Services;

/// <summary>
/// Quote lifecycle: create, price, submit for approval, send, record the customer's answer, revise, hand over.
/// Every state change runs in one transaction together with its outbox event.
/// </summary>
public sealed class QuoteService(
    IDbSession db,
    ICurrentUserAccessor currentUser,
    IQuoteRepository quotes,
    IMasterRepository master,
    ICrudRepository<QuoteHeader> headers,
    ICrudRepository<QuoteVersion> versions,
    ICrudRepository<QuoteOption> options,
    ICrudRepository<QuoteLeg> legs,
    ICrudRepository<QuoteCharge> charges,
    ICrudRepository<QuoteTerm> terms,
    ICrudRepository<QuoteApproval> approvals,
    ICrudRepository<QuoteAcceptance> acceptances,
    ICrudRepository<QuoteStatusHistory> history,
    ICrudRepository<LegAir> airLegs,
    ICrudRepository<LegOcean> oceanLegs,
    ICrudRepository<LegRoad> roadLegs,
    ICrudRepository<LegRail> railLegs,
    ICrudRepository<LegCustoms> customsLegs,
    ICrudRepository<LegCourier> courierLegs,
    ICrudRepository<LegWarehouse> warehouseLegs,
    ICrudRepository<Party> parties,
    ReferenceData refData,
    QuoteAccess access,
    FxService fx,
    QuoteTemplateService templates,
    ApprovalEngine approvalEngine,
    ApproverDirectoryLoader approverDirectory,
    IApprovalRepository approvalData,
    IEventPublisher events,
    IEntityClock clock)
{
    private const string Aggregate = "QUOTE";
    private const int FallbackValidityDays = 14;

    // ------------------------------------------------------------------ read

    private const int MaxSearchRows = 500; // the database returns at most this many per search

    /// <summary>The quotes the user may see: all of an entity, or their own and their team's.</summary>
    public async Task<List<QuoteSearchRow>> SearchAsync(QuoteSearchFilter filter, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        user.Require(AppFunctions.Quote, PermissionAction.View);
        var entities = (await refData.AllAsync<LegalEntity>(ct)).Select(e => e.LegalEntityId!.Value)
            .Where(e => filter.LegalEntityId is null || filter.LegalEntityId == e)
            .Where(e => user.Can(AppFunctions.Quote, PermissionAction.View, e));
        var team = await access.TeamAsync(user, ct);

        var rows = new List<QuoteSearchRow>();
        foreach (var entity in entities)
        {
            IEnumerable<long?> owners = user.Can(AppFunctions.QuoteAll, PermissionAction.View, entity) ? [filter.OwnerUserId]
                : team.Where(id => filter.OwnerUserId is null || filter.OwnerUserId == id).Select(id => (long?)id);
            foreach (var owner in owners)
                rows.AddRange(await quotes.SearchAsync(filter with { LegalEntityId = entity, OwnerUserId = owner }, ct));
        }
        foreach (var r in rows.Where(r => !user.Can(AppFunctions.QuoteCost, PermissionAction.View, r.LegalEntityId))) r.MarginPct = null;
        return rows.OrderByDescending(r => r.QuoteHeaderId).Take(MaxSearchRows).ToList();
    }

    public async Task<QuoteDetail> GetDetailAsync(long headerId, CancellationToken ct = default)
    {
        var (user, header) = await access.RequireAsync(headerId, AppFunctions.Quote, PermissionAction.View, ct);
        var all = await versions.ListAsync(headerId, ct: ct);
        if (!user.Can(AppFunctions.QuoteCost, PermissionAction.View, header.LegalEntityId)) all.ForEach(QuotePermissions.HideCost);
        var log = await history.ListAsync(headerId, ct: ct);
        return new QuoteDetail
        {
            Header = header,
            Rights = QuotePermissions.RightsOn(user, header, await access.TeamAsync(user, ct)),
            Versions = all,
            History = log,
            ReopenUntil = QuoteLifecycle.ReopenUntil(header.HeaderStatus, log)
        };
    }

    public async Task<QuoteVersionBundle> GetVersionAsync(long versionId, CancellationToken ct = default)
    {
        var (user, header) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.View, ct);
        var bundle = await quotes.GetVersionBundleAsync(versionId, ct) ?? throw new NotFoundException($"Quote version {versionId} was not found.");
        if (!user.Can(AppFunctions.QuoteCost, PermissionAction.View, header.LegalEntityId)) QuotePermissions.HideCost(bundle);
        return bundle;
    }

    // ------------------------------------------------------------------ create

    public async Task<QuoteDetail> CreateAsync(CreateQuoteRequest req, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        user.Require(AppFunctions.Quote, PermissionAction.Create, req.LegalEntityId);
        var entity = (await refData.AllAsync<LegalEntity>(ct)).FirstOrDefault(e => e.LegalEntityId == req.LegalEntityId)
                     ?? throw new BusinessRuleException("Unknown legal entity.");
        var allowed = await AllowedCurrenciesAsync(req.LegalEntityId, ct);
        if (allowed.Count > 0 && !allowed.Contains(req.QuoteCurrencyId))
            throw new BusinessRuleException("This currency is not allowed for quotes from this legal entity.");
        var customer = await parties.GetAsync(req.CustomerId, ct) ?? throw new BusinessRuleException("Unknown customer.");
        if (customer.PartyStatus == "BLOCKED") throw new BusinessRuleException($"{customer.PartyName} is blocked.");

        var template = req.QuoteTemplateId is { } templateId
            ? await templates.GetForQuoteAsync(templateId, req.LegalEntityId, req.CustomerId, ct) : null;
        var setup = await refData.QuotationTypeAsync(req.QuotationTypeId ?? template?.Template.QuotationTypeId, ct);
        if (!setup.Type.IsActive) throw new BusinessRuleException($"Quotation type {setup.Type.TypeName} is no longer in use.");
        if (template is not null && template.Template.QuotationTypeId != setup.Id)
            throw new BusinessRuleException($"Template '{template.Template.TemplateName}' is for another quotation type.");
        var direction = setup.DirectionFor(req.Direction);
        var warnings = new List<string>();
        var services = await refData.ServiceTypesByCodeAsync(ct);
        var requested = req.Services.Select(s => services.TryGetValue(s, out var st) ? st
            : throw new BusinessRuleException($"Unknown service '{s}'.")).ToList();
        foreach (var s in requested) setup.EnsureOffers(s);
        if (template is not null) requested = await MergeTemplateServicesAsync(template, requested, setup, warnings, ct);

        var policies = await master.ListMarginPoliciesInForceAsync(req.LegalEntityId, clock.Today, ct);
        var ctxForPolicy = new ApprovalContext { AsOf = clock.Today, LegalEntityId = req.LegalEntityId, QuoteType = req.QuoteType, QuotationTypeId = setup.Id, CustomerSegment = customer.CustomerSegment, Activities = [] };
        var validityDays = requested
            .Select(s => ApprovalEngine.PolicyFor(s.ServiceTypeId!.Value, ctxForPolicy, policies)?.DefaultValidityDays)
            .Where(d => d is not null).Select(d => d!.Value).DefaultIfEmpty(FallbackValidityDays).Min();
        validityDays = template?.Template.ValidityDays ?? validityDays;

        var headerId = await db.InTransactionAsync(async () =>
        {
            var header = await headers.SaveAsync(new QuoteHeader
            {
                QuoteNo = await master.NextDocNoAsync(req.LegalEntityId, "QUOTE", user.UserId, ct),
                LegalEntityId = req.LegalEntityId,
                BranchId = req.BranchId,
                OpportunityId = req.OpportunityId,
                CustomerId = req.CustomerId,
                ContactId = req.ContactId,
                SalespersonId = req.SalespersonId,
                OwnerUserId = user.UserId,
                QuoteType = req.QuoteType,
                QuotationTypeId = setup.Id,
                Direction = direction,
                ServiceScope = string.Join("+", requested.Select(s => s.ServiceCode)),
                CustomerRef = req.CustomerRef,
                EnquiryChannel = req.EnquiryChannel,
                EnquiryReceivedAt = req.EnquiryReceivedAt
            }, user.UserId, ct);

            var draft = new QuoteVersion
            {
                QuoteHeaderId = header.QuoteHeaderId!.Value,
                VersionNo = 1,
                QuoteCurrencyId = req.QuoteCurrencyId,
                IncotermId = req.IncotermId,
                IncotermPlace = req.IncotermPlace,
                ValidFrom = clock.Today,
                ValidTo = clock.Today.AddDays(validityDays),
                CargoReadyDate = req.CargoReadyDate,
                PaymentTermsDays = template?.Template.PaymentTermsDays ?? customer.CreditTermsDays,
                TermMonths = req.TermMonths ?? template?.Template.TermMonths,
                PriceModel = template?.Template.PriceModel,
                ManagementScope = template?.Template.ManagementScope,
                Remarks = template?.Template.Remarks,
                FxSnapshotId = await fx.TakeSnapshotAsync(entity.BaseCurrencyId, user.UserId, ct)
            };
            setup.Clean(draft);
            var version = await versions.SaveAsync(draft, user.UserId, ct);
            var versionId = version.QuoteVersionId!.Value;

            var option = await options.SaveAsync(new QuoteOption
            {
                QuoteVersionId = versionId, OptionCode = "A", OptionLabel = "Option A", IsSelected = true, SortNo = 1
            }, user.UserId, ct);

            var optionId = option.QuoteOptionId!.Value;
            if (template is null)
            {
                await CreateLegsAsync(versionId, optionId, requested, direction, 0, null, user.UserId, ct);
                await AddDefaultTermsAsync(versionId, req.LegalEntityId, setup.Id, requested, user.UserId, ct);
            }
            else
            {
                var applied = await templates.ApplyAsync(template, version, optionId, direction,
                    requested.Select(s => s.ServiceTypeId!.Value).ToHashSet(), user.UserId, ct);
                warnings.AddRange(applied.Warnings);
                var extra = requested.Where(s => template.Legs.All(l => l.Leg.ServiceTypeId != s.ServiceTypeId)).ToList();
                await CreateLegsAsync(versionId, optionId, extra, direction, applied.LastSeqNo, applied.FreightLegId, user.UserId, ct);
                // a template without terms of its own gets the usual ones
                if (template.Terms.Count == 0) await AddDefaultTermsAsync(versionId, req.LegalEntityId, setup.Id, requested, user.UserId, ct);
                if (applied.HasPrices)
                {
                    try { await RecalculateCoreAsync(versionId, user.UserId, ct); }
                    catch (BusinessRuleException ex) { warnings.Add($"Totals are not calculated yet. {ex.Message}"); }
                }
            }

            await quotes.SetHeaderStatusAsync(header.QuoteHeaderId.Value, HeaderStatus.InPreparation, versionId, null,
                null, null, null, null, null,
                template is null ? "Quote created" : $"Quote created from template '{template.Template.TemplateName}'", user.UserId, ct);
            await events.PublishAsync(CrmEvents.QuoteCreated, Aggregate, header.QuoteHeaderId.Value,
                new { header.QuoteHeaderId, header.QuoteNo, header.CustomerId, header.LegalEntityId, header.OpportunityId, versionId, req.QuoteTemplateId, quotationType = setup.Type.TypeCode },
                user.UserId, ct);
            return header.QuoteHeaderId.Value;
        }, ct);

        var detail = await GetDetailAsync(headerId, ct);
        detail.Warnings = warnings;
        return detail;
    }

    /// <summary>The template's services that were kept, in template order, then the ones added on top.</summary>
    private async Task<List<ServiceType>> MergeTemplateServicesAsync(TemplateBundle template, List<ServiceType> requested,
        QuotationTypeSetup setup, List<string> warnings, CancellationToken ct)
    {
        var types = await refData.ServiceTypesAsync(ct);
        var fromTemplate = template.Legs.Select(l => types[l.Leg.ServiceTypeId]).DistinctBy(s => s.ServiceTypeId).ToList();
        var retired = fromTemplate.Where(s => !s.IsActive).ToList();
        warnings.AddRange(retired.Select(s => $"{s.ServiceName} was left out because the service is no longer in use."));
        var notOffered = fromTemplate.Except(retired).Where(s => !setup.Offers(s)).ToList();
        warnings.AddRange(notOffered.Select(s => $"{s.ServiceName} was left out because it is not offered on {setup.Type.TypeName} quotations."));
        return fromTemplate.Except(retired).Except(notOffered)
            .Where(s => requested.Count == 0 || requested.Any(r => r.ServiceTypeId == s.ServiceTypeId))
            .Concat(requested.Where(r => fromTemplate.All(s => s.ServiceTypeId != r.ServiceTypeId)))
            .ToList();
    }

    private async Task<HashSet<long>> AllowedCurrenciesAsync(long entityId, CancellationToken ct) =>
        (await refData.ChildrenAsync<EntityCurrency>(entityId, ct)).Select(e => e.CurrencyId).ToHashSet();

    private async Task CreateLegsAsync(long versionId, long optionId, List<ServiceType> services, string direction,
        int seq, long? freightLegId, long userId, CancellationToken ct)
    {
        var clearance = new List<QuoteLeg>();
        // clearance on an import follows the main freight leg; on an export it comes first
        var ordered = direction == "EXPORT"
            ? services.OrderBy(s => s.ModeGroup == "CUSTOMS" ? 0 : 1).ThenBy(s => s.SortNo).ToList()
            : services.OrderBy(s => s.ModeGroup == "CUSTOMS" ? 1 : 0).ThenBy(s => s.SortNo).ToList();

        foreach (var st in ordered)
        {
            var leg = await legs.SaveAsync(new QuoteLeg
            {
                QuoteVersionId = versionId,
                QuoteOptionId = optionId,
                SeqNo = ++seq,
                ServiceTypeId = st.ServiceTypeId!.Value,
                ResponsibilitySide = st.ModeGroup is "AIR" or "OCEAN" or "RAIL" ? "MAIN" : null
            }, userId, ct);
            var legId = leg.QuoteLegId!.Value;
            if (st.ModeGroup is "AIR" or "OCEAN" or "RAIL") freightLegId ??= legId;
            if (st.ModeGroup == "CUSTOMS") clearance.Add(leg);

            switch (LegDetails.For(st, legId, versionId, direction))
            {
                case LegAir d: await airLegs.SaveAsync(d, userId, ct); break;
                case LegOcean d: await oceanLegs.SaveAsync(d, userId, ct); break;
                case LegRoad d: await roadLegs.SaveAsync(d, userId, ct); break;
                case LegRail d: await railLegs.SaveAsync(d, userId, ct); break;
                case LegCourier d: await courierLegs.SaveAsync(d, userId, ct); break;
                case LegWarehouse d: await warehouseLegs.SaveAsync(d, userId, ct); break;
                case LegCustoms d: await customsLegs.SaveAsync(d, userId, ct); break;
            }
        }

        // attach clearance legs to the freight leg they serve
        if (freightLegId is not null)
        {
            foreach (var leg in clearance)
            {
                leg.ParentLegId = freightLegId;
                await legs.SaveAsync(leg, userId, ct);
            }
        }
    }

    private async Task AddDefaultTermsAsync(long versionId, long entityId, long quotationTypeId, List<ServiceType> services, long userId, CancellationToken ct)
    {
        var serviceIds = services.Select(s => s.ServiceTypeId).ToHashSet();
        var defaults = (await refData.AllAsync<TermTemplate>(ct))
            .Where(t => t.IsActive && t.IsDefault)
            .Where(t => t.LegalEntityId is null || t.LegalEntityId == entityId)
            .Where(t => t.QuotationTypeId is null || t.QuotationTypeId == quotationTypeId)
            .Where(t => t.ServiceTypeId is null || serviceIds.Contains(t.ServiceTypeId))
            .OrderBy(t => t.SortNo);
        foreach (var t in defaults)
            await terms.SaveAsync(new QuoteTerm
            {
                QuoteVersionId = versionId, TermTemplateId = t.TermTemplateId, TermCategory = t.TermCategory,
                TermText = t.TermText, SortNo = t.SortNo
            }, userId, ct);
    }

    // ------------------------------------------------------------------ edit header

    public async Task<QuoteHeader> SaveHeaderAsync(QuoteHeader header, CancellationToken ct = default)
    {
        var (user, current) = await access.RequireAsync(header.QuoteHeaderId ?? 0, AppFunctions.Quote, PermissionAction.Edit, ct);
        if (HeaderStatus.Closed.Contains(current.HeaderStatus) || current.HeaderStatus == HeaderStatus.Won)
            throw new BusinessRuleException($"Quote {current.QuoteNo} is {QuoteLifecycle.Label(current.HeaderStatus)} and can no longer be edited.");
        if ((header.CustomerId != current.CustomerId || header.QuoteType != current.QuoteType || header.Direction != current.Direction)
            && (await versions.ListAsync(current.QuoteHeaderId!.Value, ct: ct)).Any(v => v.IsFrozen))
            throw new BusinessRuleException("The customer, pricing basis and direction are fixed once a version was sent.");
        if (header.ContactId is { } contactId && (contactId != current.ContactId || header.CustomerId != current.CustomerId)
            && (await refData.ChildrenAsync<Contact>(header.CustomerId, ct)).All(c => c.ContactId != contactId))
            throw new BusinessRuleException("This contact belongs to another customer.");
        if (header.BranchId is { } branchId && branchId != current.BranchId
            && (await refData.AllAsync<Branch>(ct)).All(b => b.BranchId != branchId || b.LegalEntityId != current.LegalEntityId))
            throw new BusinessRuleException("This branch belongs to another legal entity.");
        header.QuoteNo = current.QuoteNo;           // never renumbered
        header.LegalEntityId = current.LegalEntityId; // the issuing entity is fixed at creation
        header.OwnerUserId = current.OwnerUserId;
        header.QuotationTypeId = current.QuotationTypeId; // services and charges were chosen for this type
        header.Direction = (await refData.QuotationTypeAsync(header.QuotationTypeId, ct)).DirectionFor(header.Direction);
        return await headers.SaveAsync(header, user.UserId, ct);
    }

    // ------------------------------------------------------------------ pricing

    /// <summary>Recalculate chargeable quantities, VAT codes, amounts, margins and totals of a draft version.</summary>
    public async Task<QuoteVersionBundle> RecalculateAsync(long versionId, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        await db.InTransactionAsync(() => RecalculateCoreAsync(versionId, user.UserId, ct), ct);
        return await GetVersionAsync(versionId, ct);
    }

    private async Task<(QuoteVersionBundle Bundle, QuoteCalculationResult Result)> RecalculateCoreAsync(long versionId, long userId, CancellationToken ct)
    {
        var b = await quotes.GetVersionBundleAsync(versionId, ct) ?? throw new NotFoundException($"Quote version {versionId} was not found.");
        if (b.Version.VersionStatus != VersionStatus.Draft)
            throw new BusinessRuleException("Only draft versions are recalculated; create a revision to change prices.");
        var header = await headers.GetAsync(b.Version.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");
        var entity = (await refData.AllAsync<LegalEntity>(ct)).First(e => e.LegalEntityId == header.LegalEntityId);

        if (b.Version.FxSnapshotId is null)
        {
            b.Version.FxSnapshotId = await fx.TakeSnapshotAsync(entity.BaseCurrencyId, userId, ct);
            var saved = await versions.SaveAsync(b.Version, userId, ct);
            b.Version.RowVersion = saved.RowVersion;
        }
        var fxTable = await fx.LoadAsync(b.Version.FxSnapshotId.Value, ct);

        await ApplyChargeableQuantitiesAsync(b, ct);
        var providerCosts = (await refData.QuotationTypeAsync(header.QuotationTypeId, ct)).ProviderCosts;
        ManagedPricing.Apply(b, fxTable, providerCosts);
        await AssignTaxCodesAsync(b, header, entity, ct);

        var taxRates = (await refData.AllAsync<TaxCode>(ct)).ToDictionary(t => t.TaxCodeId!.Value, t => t.RatePct);
        var result = QuoteCalculator.Calculate(b, fxTable, taxRates, providerCosts);

        foreach (var c in b.Charges) await charges.SaveAsync(c, userId, ct);
        foreach (var l in b.Legs) await legs.SaveAsync(l, userId, ct);
        foreach (var o in b.Options) await options.SaveAsync(o, userId, ct);
        foreach (var a in b.Air) await airLegs.SaveAsync(a, userId, ct);
        foreach (var c in b.Courier) await courierLegs.SaveAsync(c, userId, ct);
        await quotes.UpdateVersionTotalsAsync(b.Version, userId, ct);
        return (b, result);
    }

    /// <summary>
    /// Fills chargeable quantity on each leg from the cargo lines and equipment, then sets the quantity of charges
    /// whose basis follows the cargo (per chargeable kg, W/M, kg, CBM, container, truck). On a contract the quantities are
    /// the ones expected per month, typed by the user, so they are left alone.
    /// </summary>
    private async Task ApplyChargeableQuantitiesAsync(QuoteVersionBundle b, CancellationToken ct)
    {
        var services = await refData.ServiceTypesAsync(ct);
        var equipment = (await refData.AllAsync<EquipmentType>(ct)).ToDictionary(e => e.EquipmentTypeId!.Value);
        var kg = b.Cargo.Sum(c => c.GrossWeightKg ?? 0m);
        var cbm = b.Cargo.Sum(c => ChargeableWeightCalculator.LineVolumeCbm(c.VolumeCbm, c.LengthCm, c.WidthCm, c.HeightCm, c.PackageCount));

        foreach (var leg in b.Legs)
        {
            var st = services[leg.ServiceTypeId];
            var legEquipment = b.Equipment.Where(e => e.QuoteLegId == leg.QuoteLegId).ToList();
            var containers = legEquipment.Where(e => equipment[e.EquipmentTypeId].EquipmentClass == "CONTAINER").Sum(e => e.Quantity);
            var trucks = legEquipment.Where(e => equipment[e.EquipmentTypeId].EquipmentClass == "TRUCK").Sum(e => e.Quantity);
            decimal? chargeableKg = null;

            switch (st.ServiceCode)
            {
                case "AIR":
                    var air = b.Air.FirstOrDefault(a => a.QuoteLegId == leg.QuoteLegId);
                    var divisor = air?.VolumetricDivisor ?? st.VolumetricDivisor ?? 6000m;
                    chargeableKg = kg + cbm == 0 ? null : ChargeableWeightCalculator.AirChargeableKg(kg, cbm, divisor);
                    if (air is not null)
                    {
                        air.ActualWeightKg = kg;
                        air.VolumeWeightKg = Money.Round(ChargeableWeightCalculator.VolumetricWeightKg(cbm, divisor));
                        air.ChargeableWeightKg = chargeableKg;
                    }
                    (leg.ChargeableQty, leg.ChargeableUom) = (chargeableKg, "KG");
                    break;
                case "COURIER":
                    var cr = b.Courier.FirstOrDefault(a => a.QuoteLegId == leg.QuoteLegId);
                    chargeableKg = kg + cbm == 0 ? null : ChargeableWeightCalculator.AirChargeableKg(kg, cbm, cr?.VolumetricDivisor ?? 5000m);
                    if (cr is not null) cr.ChargeableWeightKg = chargeableKg;
                    (leg.ChargeableQty, leg.ChargeableUom) = (chargeableKg, "KG");
                    break;
                case "OCEAN_LCL":
                    (leg.ChargeableQty, leg.ChargeableUom) = (kg + cbm == 0 ? null : ChargeableWeightCalculator.LclRevenueTons(kg, cbm), "WM");
                    break;
                case "ROAD_LTL":
                    chargeableKg = kg + cbm == 0 ? null : ChargeableWeightCalculator.RoadChargeableKg(kg, cbm, st.CbmToKgFactor ?? 333m);
                    (leg.ChargeableQty, leg.ChargeableUom) = (chargeableKg, "KG");
                    break;
                default:
                    if (containers > 0) (leg.ChargeableQty, leg.ChargeableUom) = (containers, "CONTAINER");
                    else if (trucks > 0) (leg.ChargeableQty, leg.ChargeableUom) = (trucks, "TRUCK");
                    break;
            }

            if (b.Version.TermMonths is not null) continue;
            foreach (var c in b.Charges.Where(c => c.QuoteLegId == leg.QuoteLegId))
            {
                decimal? q = c.Basis switch
                {
                    "PER_CHARGEABLE_KG" => chargeableKg ?? (leg.ChargeableUom == "KG" ? leg.ChargeableQty : null),
                    "PER_WM" => leg.ChargeableUom == "WM" ? leg.ChargeableQty : null,
                    "PER_KG" => kg > 0 ? kg : null,
                    "PER_CBM" => cbm > 0 ? Money.Round(cbm, 3) : null,
                    ChargeUnits.PerContainer or ChargeUnits.PerTruck => ChargeUnits.CountOnLeg(c, legEquipment, equipment),
                    _ => null
                };
                if (q is not null) c.Quantity = q.Value;
            }
        }
    }

    private async Task AssignTaxCodesAsync(QuoteVersionBundle b, QuoteHeader header, LegalEntity entity, CancellationToken ct)
    {
        var rules = await refData.AllAsync<TaxRule>(ct);
        var services = await refData.ServiceTypesAsync(ct);
        var locations = (await refData.AllAsync<Location>(ct)).ToDictionary(l => l.LocationId!.Value);
        var customer = await parties.GetAsync(header.CustomerId, ct);
        var vatRegistered = !string.IsNullOrWhiteSpace(customer?.VatRegNo);

        foreach (var c in b.Charges.Where(c => c.TaxCodeId is null))
        {
            var leg = b.Legs.First(l => l.QuoteLegId == c.QuoteLegId);
            var st = services[leg.ServiceTypeId];
            long? o = leg.OriginLocationId is { } oid && locations.TryGetValue(oid, out var lo) ? lo.CountryId : null;
            long? d = leg.DestinationLocationId is { } did && locations.TryGetValue(did, out var ld) ? ld.CountryId : null;
            var place = TaxResolver.PlaceOfSupply(st.ModeGroup, header.Direction, o, d);
            c.TaxCodeId = TaxResolver.Resolve(rules, entity.CountryId, c.ChargeCategory, leg.ServiceTypeId, place, vatRegistered);
        }
    }

    public async Task<QuoteVersionBundle> RefreshFxAsync(long versionId, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        await db.InTransactionAsync(async () =>
        {
            var v = await RequireVersionAsync(versionId, ct);
            if (v.VersionStatus != VersionStatus.Draft) throw new BusinessRuleException("FX can only be refreshed on a draft version.");
            var header = await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");
            var entity = (await refData.AllAsync<LegalEntity>(ct)).First(e => e.LegalEntityId == header.LegalEntityId);
            v.FxSnapshotId = await fx.TakeSnapshotAsync(entity.BaseCurrencyId, user.UserId, ct);
            await versions.SaveAsync(v, user.UserId, ct);
            await RecalculateCoreAsync(versionId, user.UserId, ct);
        }, ct);
        return await GetVersionAsync(versionId, ct);
    }

    // ------------------------------------------------------------------ approval

    public async Task<SubmitResult> SubmitAsync(long versionId, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        return await db.InTransactionAsync(async () =>
        {
            var (b, calc) = await RecalculateCoreAsync(versionId, user.UserId, ct);
            var v = b.Version;
            QuoteLifecycle.EnsureCanMove(v.VersionStatus, VersionStatus.PendingApproval);
            if (!b.Charges.Any(c => QuoteCalculator.IsIncluded(c) && c.SellRate is not null))
                throw new BusinessRuleException("Add at least one priced charge before submitting.");

            var header = await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");
            var customer = await parties.GetAsync(header.CustomerId, ct) ?? throw new NotFoundException("Customer not found.");
            var fxTable = await fx.LoadAsync(v.FxSnapshotId!.Value, ct);

            decimal? creditLimitBase = null;
            decimal outstandingBase = 0m;
            if (customer.CreditLimit is { } limit)
            {
                var ccy = customer.CreditCurrencyId ?? fxTable.BaseCurrencyId;
                if (fxTable.Has(ccy))
                {
                    creditLimitBase = fxTable.SellToBase(limit, ccy);
                    outstandingBase = fxTable.SellToBase(customer.OutstandingAmount ?? 0m, ccy);
                }
            }

            var rules = await refData.AllAsync<ApprovalRule>(ct);
            var inForce = rules.Where(r => r.IsActive && (r.LegalEntityId is null || r.LegalEntityId == header.LegalEntityId)).ToList();
            var setup = await refData.QuotationTypeAsync(header.QuotationTypeId, ct);
            var names = (await refData.ServiceTypesAsync(ct)).ToDictionary(kv => kv.Key, kv => setup.NameOf(kv.Value));
            var ctx = new ApprovalContext
            {
                AsOf = clock.Today,
                LegalEntityId = header.LegalEntityId,
                QuoteType = header.QuoteType,
                QuotationTypeId = header.QuotationTypeId,
                CustomerSegment = customer.CustomerSegment,
                Activities = calc.Activities,
                Departments = inForce.All(r => r.ApproverType != "DEPARTMENT") ? []
                    : DepartmentRouting.Split(b, calc.PricedOptionId, header.LegalEntityId, setup.Id, await refData.AllAsync<Department>(ct),
                        await approvalData.ListDepartmentServicesAsync(ct), names),
                TotalMarginBase = v.MarginBase ?? 0m,
                TotalSellBase = calc.OwedSellBase,
                CreditExposureBase = QuoteCalculator.CreditExposure(calc, v.PaymentTermsDays ?? customer.CreditTermsDays ?? 0),
                ValidityDays = (v.ValidTo - v.ValidFrom).Days,
                PaymentTermsDays = v.PaymentTermsDays,
                CustomerCreditTermsDays = customer.CreditTermsDays,
                CreditLimitBase = creditLimitBase,
                OutstandingBase = outstandingBase,
                HasManualBuyRate = b.Charges.Any(c => c.BuySource == "MANUAL"),
                CreatorLineManagerId = await ApproverAboveAsync(user, header, v, ct)
            };
            var policies = await master.ListMarginPoliciesInForceAsync(header.LegalEntityId, clock.Today, ct);
            var steps = (await approverDirectory.LoadAsync(ct)).Route(approvalEngine.Evaluate(ctx, rules, policies, names), header.LegalEntityId,
                new HashSet<long> { header.OwnerUserId, v.CreatedById ?? 0 });

            // an earlier round of approvals never carries over
            foreach (var old in b.Approvals.Where(a => a.Decision == ApprovalDecision.Pending))
            {
                old.Decision = ApprovalDecision.Cancelled;
                await approvals.SaveAsync(old, user.UserId, ct);
            }

            if (steps.Count == 0)
            {
                await quotes.SetVersionStatusAsync(versionId, VersionStatus.Released, ApprovalStatus.NotRequired, null, "No approval required", user.UserId, ct);
                await events.PublishAsync(CrmEvents.VersionReleased, Aggregate, header.QuoteHeaderId!.Value,
                    new { header.QuoteNo, versionId, v.VersionNo, v.MarginPct }, user.UserId, ct);
                return new SubmitResult(VersionStatus.Released, ApprovalStatus.NotRequired, []);
            }

            foreach (var s in steps)
            {
                await approvals.SaveAsync(new QuoteApproval
                {
                    QuoteVersionId = versionId, ApprovalRuleId = s.ApprovalRuleId, StepNo = s.StepNo,
                    RequiredRoleId = s.RequiredRoleId, AssignedToId = s.AssignedToId, TriggerReason = Truncate(s.Reason, 500),
                    DepartmentId = s.DepartmentId, ScopeText = s.ScopeText is null ? null : Truncate(s.ScopeText, 500), ScopeSellBase = s.SellBase, ScopeMarginBase = s.MarginBase
                }, user.UserId, ct);
            }
            await quotes.SetVersionStatusAsync(versionId, VersionStatus.PendingApproval, ApprovalStatus.Pending, null,
                Truncate(string.Join(" | ", steps.Select(Label).Distinct()), 500), user.UserId, ct);
            await events.PublishAsync(CrmEvents.ApprovalRequested, Aggregate, header.QuoteHeaderId!.Value,
                new { header.QuoteNo, versionId, v.VersionNo, v.MarginPct, steps }, user.UserId, ct);
            return new SubmitResult(VersionStatus.PendingApproval, ApprovalStatus.Pending, steps.Select(Label).Distinct().ToList());
        }, ct);
    }

    private static string Label(ApprovalStep s) => s.DepartmentName is null || s.DepartmentId is null ? s.Reason : $"{s.DepartmentName}: {s.Reason}";

    /// <summary>The line manager who signs off; when that person's role cannot approve, the next one up who can.</summary>
    private async Task<long?> ApproverAboveAsync(CurrentUser user, QuoteHeader header, QuoteVersion v, CancellationToken ct) =>
        QuotePermissions.ApproverAbove(user.UserId, await refData.AllAsync<AppUser>(ct),
            await master.ListQuoteApproversAsync(header.LegalEntityId, ct), new HashSet<long> { header.OwnerUserId, v.CreatedById ?? 0 });

    /// <summary>Pull a version back to draft (from pending approval or released) to change it; open approvals are cancelled.</summary>
    public async Task ReopenAsync(long versionId, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        await db.InTransactionAsync(async () =>
        {
            var v = await RequireVersionAsync(versionId, ct);
            QuoteLifecycle.EnsureCanMove(v.VersionStatus, VersionStatus.Draft);
            await CancelOpenApprovalsAsync(versionId, user.UserId, ct);
            await quotes.SetVersionStatusAsync(versionId, VersionStatus.Draft, ApprovalStatus.NotSubmitted, null, "Reopened for editing", user.UserId, ct);
        }, ct);
    }

    // ------------------------------------------------------------------ customer facing

    public async Task SendAsync(long versionId, SendRequest req, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.QuoteSend, PermissionAction.Edit, ct);
        await db.InTransactionAsync(async () =>
        {
            var v = await RequireVersionAsync(versionId, ct);
            QuoteLifecycle.EnsureCanMove(v.VersionStatus, VersionStatus.Sent);
            if (v.ValidTo < clock.Today) throw new BusinessRuleException("The validity date has passed. Reopen the version and extend it.");
            var header = await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");

            var customer = await parties.GetAsync(header.CustomerId, ct);
            if (customer?.PartyStatus == "BLOCKED") throw new BusinessRuleException($"{customer.PartyName} is blocked.");

            // the customer holds one live version at a time
            foreach (var other in (await versions.ListAsync(v.QuoteHeaderId, ct: ct))
                         .Where(o => o.QuoteVersionId != versionId && VersionStatus.Live.Contains(o.VersionStatus)))
                await quotes.SetVersionStatusAsync(other.QuoteVersionId!.Value, VersionStatus.Superseded, null, null,
                    $"Superseded by v{v.VersionNo}", user.UserId, ct);

            await quotes.SetVersionStatusAsync(versionId, VersionStatus.Sent, null, req.SentTo, req.Remarks, user.UserId, ct);
            await quotes.SetHeaderStatusAsync(header.QuoteHeaderId!.Value, QuoteLifecycle.HeaderStatusAfterSend(header.HeaderStatus),
                versionId, null, null, null, null, null, null, $"v{v.VersionNo} sent", user.UserId, ct);
            await events.PublishAsync(CrmEvents.VersionSent, Aggregate, header.QuoteHeaderId.Value,
                new { header.QuoteNo, versionId, v.VersionNo, req.SentTo, v.ValidTo, v.TotalSellQuoteCcy, v.QuoteCurrencyId },
                user.UserId, ct);
        }, ct);
    }

    public async Task RespondAsync(long versionId, CustomerResponseRequest req, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.QuoteAnswer, PermissionAction.Edit, ct);
        await db.InTransactionAsync(async () =>
        {
            var v = await RequireVersionAsync(versionId, ct);
            var header = await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");
            var headerId = header.QuoteHeaderId!.Value;

            switch (req.Response)
            {
                case VersionStatus.Accepted:
                {
                    QuoteLifecycle.EnsureCanMove(v.VersionStatus, VersionStatus.Accepted);
                    if (v.ValidTo < clock.Today) throw new BusinessRuleException("This version has expired; send a revision before accepting.");
                    var opts = await options.ListAsync(versionId, ct: ct);
                    var optionId = req.QuoteOptionId ?? opts.FirstOrDefault(o => o.IsSelected)?.QuoteOptionId
                                   ?? (opts.Count == 1 ? opts[0].QuoteOptionId : null)
                                   ?? throw new BusinessRuleException("Choose which option the customer accepted.");
                    if (opts.All(o => o.QuoteOptionId != optionId)) throw new BusinessRuleException("That option is not part of this version.");
                    await acceptances.SaveAsync(new QuoteAcceptance
                    {
                        QuoteVersionId = versionId, QuoteOptionId = optionId, AcceptedByName = req.AcceptedByName,
                        AcceptanceChannel = req.AcceptanceChannel, CustomerPoRef = req.CustomerPoRef,
                        AcceptedAt = clock.Now, Remarks = req.Remarks
                    }, user.UserId, ct);
                    await WithdrawUnsentAsync(headerId, $"v{v.VersionNo} was accepted", user.UserId, ct);
                    await quotes.SetVersionStatusAsync(versionId, VersionStatus.Accepted, null, null, req.Remarks, user.UserId, ct);
                    await quotes.SetHeaderStatusAsync(headerId, HeaderStatus.Won, versionId, versionId, null, null, null, null, null,
                        $"v{v.VersionNo} accepted", user.UserId, ct);
                    await events.PublishAsync(CrmEvents.QuoteAccepted, Aggregate, headerId,
                        new { header.QuoteNo, header.CustomerId, versionId, v.VersionNo, optionId, req.CustomerPoRef, header.QuoteType },
                        user.UserId, ct);
                    break;
                }
                case VersionStatus.Declined:
                    QuoteLifecycle.EnsureCanMove(v.VersionStatus, VersionStatus.Declined);
                    RequireReason(req.LostReason, LostReason.All);
                    await WithdrawUnsentAsync(headerId, $"v{v.VersionNo} was declined", user.UserId, ct);
                    await quotes.SetVersionStatusAsync(versionId, VersionStatus.Declined, null, null, req.Remarks, user.UserId, ct);
                    await quotes.SetHeaderStatusAsync(headerId, HeaderStatus.Lost, versionId, null, req.LostReason, req.Remarks,
                        req.CompetitorName, null, null, $"v{v.VersionNo} declined", user.UserId, ct);
                    await events.PublishAsync(CrmEvents.QuoteLost, Aggregate, headerId,
                        new { header.QuoteNo, versionId, req.LostReason, req.CompetitorName }, user.UserId, ct);
                    break;
                case VersionStatus.Countered:
                    QuoteLifecycle.EnsureCanMove(v.VersionStatus, VersionStatus.Countered);
                    await quotes.SetVersionStatusAsync(versionId, VersionStatus.Countered, null, null, req.Remarks, user.UserId, ct);
                    await quotes.SetHeaderStatusAsync(headerId, HeaderStatus.Negotiating, null, null, null, null, null, null, null,
                        $"Customer countered v{v.VersionNo}", user.UserId, ct);
                    await events.PublishAsync(CrmEvents.CustomerCountered, Aggregate, headerId,
                        new { header.QuoteNo, versionId, req.Remarks }, user.UserId, ct);
                    break;
                default:
                    throw new BusinessRuleException("Response must be ACCEPTED, DECLINED or COUNTERED.");
            }
        }, ct);
    }

    /// <summary>
    /// Start a new version from one that was sent, also when it has expired, was replaced or was taken back. Only one version may be
    /// in preparation at a time.
    /// </summary>
    public async Task<long> ReviseAsync(long versionId, ReviseRequest req, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        if (string.IsNullOrWhiteSpace(req.Reason)) throw new BusinessRuleException("Give a reason for the revision.");
        return await db.InTransactionAsync(async () =>
        {
            var v = await RequireVersionAsync(versionId, ct);
            var header = await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");
            EnsureOpen(header);
            if (!QuoteLifecycle.CanRevise(v.VersionStatus))
                throw new BusinessRuleException($"A {QuoteLifecycle.Label(v.VersionStatus)} version is changed by reopening it, not by a revision.");
            var all = await versions.ListAsync(v.QuoteHeaderId, ct: ct);
            if (all.Any(o => VersionStatus.Internal.Contains(o.VersionStatus)))
                throw new BusinessRuleException("A revision is already being prepared for this quote.");

            var newId = await CopyToDraftAsync(header, v, all, req.Reason, user.UserId, ct);
            var withCustomer = all.Any(o => VersionStatus.Live.Contains(o.VersionStatus));
            await quotes.SetHeaderStatusAsync(header.QuoteHeaderId!.Value, withCustomer ? HeaderStatus.Negotiating : HeaderStatus.InPreparation, newId, null,
                null, null, null, null, null, Truncate($"Revision of v{v.VersionNo} started: {req.Reason}", 1000), user.UserId, ct);
            await events.PublishAsync(CrmEvents.VersionRevised, Aggregate, header.QuoteHeaderId.Value,
                new { header.QuoteNo, fromVersionId = versionId, newVersionId = newId, req.Reason }, user.UserId, ct);
            return newId;
        }, ct);
    }

    /// <summary>
    /// Copies a version into the next draft. An offer that is no longer running starts today with the same number of days and today's
    /// exchange rates; buy rates are copied as they are.
    /// </summary>
    private async Task<long> CopyToDraftAsync(QuoteHeader header, QuoteVersion source, List<QuoteVersion> all, string reason, long userId, CancellationToken ct)
    {
        var newId = await quotes.CloneVersionAsync(source.QuoteVersionId!.Value, all.Max(o => o.VersionNo) + 1, Truncate(reason, 500), userId, ct);
        if (!VersionStatus.Live.Contains(source.VersionStatus) || source.ValidTo < clock.Today)
        {
            var entity = (await refData.AllAsync<LegalEntity>(ct)).First(e => e.LegalEntityId == header.LegalEntityId);
            var draft = await RequireVersionAsync(newId, ct);
            var days = (source.ValidTo - source.ValidFrom).Days;
            (draft.ValidFrom, draft.ValidTo) = (clock.Today, clock.Today.AddDays(days));
            draft.FxSnapshotId = await fx.TakeSnapshotAsync(entity.BaseCurrencyId, userId, ct);
            await versions.SaveAsync(draft, userId, ct);
        }
        // a version that was never priced has nothing to total yet; submitting calculates again and says what is missing
        try { await RecalculateCoreAsync(newId, userId, ct); }
        catch (BusinessRuleException) { }
        return newId;
    }

    /// <summary>Take back an offer the customer has not answered. The quote goes on with the draft being prepared, or with a copy of the offer.</summary>
    public async Task<long> WithdrawOfferAsync(long versionId, ReasonRequest req, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.QuoteReopen, PermissionAction.Edit, ct);
        if (string.IsNullOrWhiteSpace(req.Reason)) throw new BusinessRuleException("Say why the offer is withdrawn.");
        return await db.InTransactionAsync(async () =>
        {
            var v = await RequireVersionAsync(versionId, ct);
            if (!VersionStatus.Live.Contains(v.VersionStatus)) throw new BusinessRuleException("Only an offer that is with the customer can be withdrawn.");
            var header = await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");
            var all = await versions.ListAsync(v.QuoteHeaderId, ct: ct);
            await quotes.SetVersionStatusAsync(versionId, VersionStatus.Withdrawn, null, null, Truncate(req.Reason, 1000), user.UserId, ct);
            var draftId = all.FirstOrDefault(o => VersionStatus.Internal.Contains(o.VersionStatus))?.QuoteVersionId
                          ?? await CopyToDraftAsync(header, v, all, req.Reason, user.UserId, ct);
            await quotes.SetHeaderStatusAsync(header.QuoteHeaderId!.Value, HeaderStatus.InPreparation, draftId, null, null, null, null, null, null,
                Truncate($"v{v.VersionNo} withdrawn: {req.Reason}", 1000), user.UserId, ct);
            await events.PublishAsync(CrmEvents.VersionWithdrawn, Aggregate, header.QuoteHeaderId.Value,
                new { header.QuoteNo, header.CustomerId, versionId, v.VersionNo, req.Reason }, user.UserId, ct);
            return draftId;
        }, ct);
    }

    /// <summary>Drop a version that was never sent and fall back to the offer before it. Its number is not used again.</summary>
    public async Task<long> DiscardAsync(long versionId, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        return await db.InTransactionAsync(async () =>
        {
            var v = await RequireVersionAsync(versionId, ct);
            if (!VersionStatus.Internal.Contains(v.VersionStatus)) throw new BusinessRuleException("Only a version that was never sent can be discarded.");
            var others = (await versions.ListAsync(v.QuoteHeaderId, ct: ct)).Where(o => o.QuoteVersionId != versionId);
            var (back, status) = QuoteLifecycle.AfterDiscard(others)
                ?? throw new BusinessRuleException("There is no earlier offer to go back to. Cancel the quotation instead.");
            await WithdrawUnsentAsync(v.QuoteHeaderId, "Discarded", user.UserId, ct);
            await quotes.SetHeaderStatusAsync(v.QuoteHeaderId, status, back.QuoteVersionId, null, null, null, null, null, null,
                $"v{v.VersionNo} discarded, back to v{back.VersionNo}", user.UserId, ct);
            return back.QuoteVersionId!.Value;
        }, ct);
    }

    public async Task MarkLostAsync(long headerId, MarkLostRequest req, CancellationToken ct = default)
    {
        RequireReason(req.LostReason, LostReason.All);
        await CloseAsync(headerId, HeaderStatus.Lost, VersionStatus.Declined, req.LostReason, null, req.Remarks, req.CompetitorName, CrmEvents.QuoteLost, ct);
    }

    public async Task CancelAsync(long headerId, CancelRequest req, CancellationToken ct = default)
    {
        RequireReason(req.Reason, CancelReason.All);
        await CloseAsync(headerId, HeaderStatus.Cancelled, VersionStatus.Withdrawn, null, req.Reason, req.Remarks, null, CrmEvents.QuoteCancelled, ct);
    }

    private async Task CloseAsync(long headerId, string headerStatus, string liveVersionStatus, string? lostReason, string? cancelReason, string? remarks,
        string? competitor, string eventType, CancellationToken ct)
    {
        var (user, _) = await access.RequireAsync(headerId, AppFunctions.QuoteClose, PermissionAction.Edit, ct);
        await db.InTransactionAsync(async () =>
        {
            var header = await headers.GetAsync(headerId, ct) ?? throw new NotFoundException("Quote not found.");
            EnsureOpen(header);
            await WithdrawUnsentAsync(headerId, remarks, user.UserId, ct);
            foreach (var v in (await versions.ListAsync(headerId, ct: ct)).Where(v => VersionStatus.Live.Contains(v.VersionStatus)))
                await quotes.SetVersionStatusAsync(v.QuoteVersionId!.Value, liveVersionStatus, null, null, remarks, user.UserId, ct);
            await quotes.SetHeaderStatusAsync(headerId, headerStatus, null, null, lostReason, remarks, competitor, cancelReason, null, remarks, user.UserId, ct);
            await events.PublishAsync(eventType, Aggregate, headerId, new { header.QuoteNo, reason = lostReason ?? cancelReason, remarks, competitor }, user.UserId, ct);
        }, ct);
    }

    /// <summary>Continue a lost or cancelled quote with a new draft copied from the version it ended with.</summary>
    public async Task<long> ReopenQuoteAsync(long headerId, ReasonRequest req, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireAsync(headerId, AppFunctions.QuoteReopen, PermissionAction.Edit, ct);
        if (string.IsNullOrWhiteSpace(req.Reason)) throw new BusinessRuleException("Say why the quotation is reopened.");
        return await db.InTransactionAsync(async () =>
        {
            var header = await headers.GetAsync(headerId, ct) ?? throw new NotFoundException("Quote not found.");
            var until = QuoteLifecycle.ReopenUntil(header.HeaderStatus, await history.ListAsync(headerId, ct: ct))
                        ?? throw new BusinessRuleException("Only a lost or cancelled quotation can be reopened.");
            if (until < clock.Today)
                throw new BusinessRuleException($"This quotation was closed more than {QuoteLifecycle.ReopenDays} days ago. Create a new one.");
            var all = await versions.ListAsync(headerId, ct: ct);
            var last = all.FirstOrDefault(v => v.QuoteVersionId == header.CurrentVersionId) ?? all.MaxBy(v => v.VersionNo)!;
            var newId = await CopyToDraftAsync(header, last, all, req.Reason, user.UserId, ct);
            await quotes.SetHeaderStatusAsync(headerId, HeaderStatus.InPreparation, newId, null, null, null, null, null, null,
                Truncate($"Reopened: {req.Reason}", 1000), user.UserId, ct);
            await events.PublishAsync(CrmEvents.QuoteReopened, Aggregate, headerId,
                new { header.QuoteNo, fromStatus = header.HeaderStatus, newVersionId = newId, req.Reason }, user.UserId, ct);
            return newId;
        }, ct);
    }

    private static void EnsureOpen(QuoteHeader header)
    {
        if (HeaderStatus.Closed.Contains(header.HeaderStatus) || header.HeaderStatus == HeaderStatus.Won)
            throw new BusinessRuleException($"Quote {header.QuoteNo} is already {QuoteLifecycle.Label(header.HeaderStatus)}.");
    }

    private static void RequireReason(string? reason, string[] allowed)
    {
        if (!allowed.Contains(reason)) throw new BusinessRuleException($"Choose a reason: {string.Join(", ", allowed.Select(QuoteLifecycle.Label))}.");
    }

    /// <summary>Ends whatever is still being prepared or approved, so that nobody goes on working on it.</summary>
    private async Task WithdrawUnsentAsync(long headerId, string? remarks, long userId, CancellationToken ct)
    {
        foreach (var v in (await versions.ListAsync(headerId, ct: ct)).Where(v => VersionStatus.Internal.Contains(v.VersionStatus)))
        {
            await CancelOpenApprovalsAsync(v.QuoteVersionId!.Value, userId, ct);
            await quotes.SetVersionStatusAsync(v.QuoteVersionId.Value, VersionStatus.Withdrawn,
                v.VersionStatus == VersionStatus.PendingApproval ? ApprovalStatus.NotSubmitted : null, null, remarks, userId, ct);
        }
    }

    private async Task CancelOpenApprovalsAsync(long versionId, long userId, CancellationToken ct)
    {
        foreach (var a in (await approvals.ListAsync(versionId, ct: ct)).Where(a => a.Decision == ApprovalDecision.Pending))
        {
            a.Decision = ApprovalDecision.Cancelled;
            await approvals.SaveAsync(a, userId, ct);
        }
    }

    /// <summary>
    /// Hand a won quote to Operations. The event carries the accepted version in full so the job can be created
    /// from it (legs are copied to the job, not referenced).
    /// </summary>
    public async Task HandoverAsync(long headerId, HandoverRequest req, CancellationToken ct = default)
    {
        var (user, _) = await access.RequireAsync(headerId, AppFunctions.QuoteHandover, PermissionAction.Edit, ct);
        await db.InTransactionAsync(async () =>
        {
            var header = await headers.GetAsync(headerId, ct) ?? throw new NotFoundException("Quote not found.");
            if (header.HeaderStatus != HeaderStatus.Won || header.ApprovedVersionId is null)
                throw new BusinessRuleException("Only a won quote can be handed over to Operations.");
            var bundle = await quotes.GetVersionBundleAsync(header.ApprovedVersionId.Value, ct);
            var acceptance = (await acceptances.ListAsync(header.ApprovedVersionId.Value, ct: ct)).FirstOrDefault();
            await quotes.SetHeaderStatusAsync(headerId, HeaderStatus.HandedOver, null, null, null, null, null, null, req.JobRef,
                req.Remarks ?? "Handed over to Operations", user.UserId, ct);
            await events.PublishAsync(CrmEvents.HandoverRequested, Aggregate, headerId,
                new { header.QuoteNo, header.CustomerId, header.LegalEntityId, req.JobRef, acceptance, version = bundle },
                user.UserId, ct);
        }, ct);
    }

    /// <summary>Daily, per legal entity: sent or countered versions past their validity become EXPIRED (and so does the quote if it was the live one).</summary>
    public async Task<int> ExpireDueAsync(long legalEntityId, long systemUserId, CancellationToken ct = default)
    {
        var due = await quotes.ListVersionsToExpireAsync(legalEntityId, clock.Today, ct);
        foreach (var row in due)
        {
            await db.InTransactionAsync(async () =>
            {
                await quotes.SetVersionStatusAsync(row.QuoteVersionId, VersionStatus.Expired, null, null, "Validity ended", systemUserId, ct);
                var header = await headers.GetAsync(row.QuoteHeaderId, ct);
                if (header?.CurrentVersionId == row.QuoteVersionId && !HeaderStatus.Closed.Contains(header.HeaderStatus))
                    await quotes.SetHeaderStatusAsync(row.QuoteHeaderId, HeaderStatus.Expired, null, null, null, null, null, null, null,
                        $"v{row.VersionNo} expired", systemUserId, ct);
                await events.PublishAsync(CrmEvents.QuoteExpired, Aggregate, row.QuoteHeaderId,
                    new { row.QuoteVersionId, row.VersionNo, row.ValidTo }, systemUserId, ct);
            }, ct);
        }
        return due.Count;
    }

    // ------------------------------------------------------------------ helpers

    private async Task<QuoteVersion> RequireVersionAsync(long versionId, CancellationToken ct) =>
        await versions.GetAsync(versionId, ct) ?? throw new NotFoundException($"Quote version {versionId} was not found.");

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
