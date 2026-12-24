using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Business.Services;

/// <summary>What was copied from a template into a new quote version.</summary>
public sealed record TemplateApplied(int LastSeqNo, long? FreightLegId, bool HasPrices, List<string> Warnings);

/// <summary>
/// Quotation templates: standard ones shared by the team and each user's own. A quote started from a template gets a
/// copy, so later changes to either side never touch the other.
/// </summary>
public sealed class QuoteTemplateService(
    IDbSession db,
    ICurrentUserAccessor currentUser,
    ITemplateRepository templates,
    IQuoteRepository quotes,
    ICrudRepository<QuoteTemplate> headers,
    ICrudRepository<TemplateLeg> templateLegs,
    ICrudRepository<TemplateEquipment> templateEquipment,
    ICrudRepository<TemplateCharge> templateCharges,
    ICrudRepository<TemplateTerm> templateTerms,
    ICrudRepository<QuoteLeg> quoteLegs,
    ICrudRepository<LegEquipment> quoteEquipment,
    ICrudRepository<QuoteTerm> quoteTerms,
    QuoteEditService edit,
    QuoteAccess access,
    ReferenceData refData)
{
    // ------------------------------------------------------------------ read

    public async Task<List<QuoteTemplate>> ListAsync(bool includeInactive, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        if (!user.Can(AppFunctions.Template, PermissionAction.View)) return []; // the new-quote screen then offers none
        return (await headers.ListAsync(activeOnly: !includeInactive, ct: ct)).Where(t => QuoteTemplates.CanSee(t, user)).ToList();
    }

    public async Task<TemplateBundle> GetAsync(long id, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        var b = await RequireAsync(id, user, ct);
        if (!user.CanSeeBuyRates) QuoteTemplates.HideBuySide(b);
        return b;
    }

    // ------------------------------------------------------------------ save

    public async Task<TemplateBundle> SaveAsync(long? id, TemplateBundle b, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        b.Template.QuoteTemplateId = id;
        await db.InTransactionAsync(async () =>
        {
            if (id is { } existingId)
            {
                var stored = await RequireAsync(existingId, user, ct);
                EnsureCanEdit(stored.Template, user);
                b.Template.OwnerUserId = stored.Template.OwnerUserId;
                if (!user.CanSeeBuyRates) QuoteTemplates.RestoreBuySide(b, stored);
            }
            else
            {
                user.Require(AppFunctions.Template, PermissionAction.Create);
                b.Template.OwnerUserId = null; // a new template always belongs to the user who saves it
                if (!user.CanSeeBuyRates) QuoteTemplates.HideBuySide(b);
            }
            await StoreAsync(b, user, ct);
        }, ct);
        return await GetAsync(b.Template.QuoteTemplateId!.Value, ct);
    }

    /// <summary>Save an existing quote version, in any status, as a new template.</summary>
    public async Task<TemplateBundle> CreateFromVersionAsync(long versionId, TemplateFromVersionRequest req, CancellationToken ct = default)
    {
        var (user, header) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.View, ct);
        user.Require(AppFunctions.Template, PermissionAction.Create);
        var version = await quotes.GetVersionBundleAsync(versionId, ct) ?? throw new NotFoundException($"Quote version {versionId} was not found.");
        var library = (await refData.AllAsync<TermTemplate>(ct)).ToDictionary(t => t.TermTemplateId!.Value, t => t.TermText);
        var b = QuoteTemplates.FromVersion(header, version, req, library, await ServiceCodesAsync(ct));
        await db.InTransactionAsync(() => StoreAsync(b, user, ct), ct);
        return await GetAsync(b.Template.QuoteTemplateId!.Value, ct);
    }

    /// <summary>Copy any visible template into the user's own, to customise it.</summary>
    public async Task<TemplateBundle> CopyAsync(long id, TemplateCopyRequest req, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        user.Require(AppFunctions.Template, PermissionAction.Create);
        var b = await RequireAsync(id, user, ct);
        b.Template.QuoteTemplateId = null;
        b.Template.TemplateName = req.TemplateName;
        b.Template.TemplateScope = TemplateScope.Custom;
        b.Template.OwnerUserId = null;
        b.Template.IsActive = true;
        await db.InTransactionAsync(() => StoreAsync(b, user, ct), ct);
        return await GetAsync(b.Template.QuoteTemplateId!.Value, ct);
    }

    /// <summary>Archive a template, or bring it back. Quotes made from it are not affected.</summary>
    public async Task SetActiveAsync(long id, TemplateActiveRequest req, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        var t = (await RequireAsync(id, user, ct)).Template;
        EnsureCanEdit(t, user);
        t.IsActive = req.IsActive;
        t.RowVersion = req.RowVersion;
        await headers.SaveAsync(t, user.UserId, ct);
    }

    private async Task StoreAsync(TemplateBundle b, CurrentUser user, CancellationToken ct)
    {
        var t = b.Template;
        t.TemplateName = t.TemplateName.Trim();
        if (t.TemplateName.Length == 0) throw new BusinessRuleException("Give the template a name.");
        if (b.Legs.Count == 0) throw new BusinessRuleException("Add at least one service to the template.");
        if (t.TemplateScope == TemplateScope.Standard)
        {
            if (!QuoteTemplates.CanManage(t.LegalEntityId, user))
                throw new ForbiddenException("Your role cannot save standard templates. Save it as your own instead.");
            t.OwnerUserId = null;
        }
        else
        {
            t.OwnerUserId ??= user.UserId;
            t.LegalEntityId ??= user.LegalEntityId;
            user.Require(AppFunctions.Template, PermissionAction.Edit, t.LegalEntityId);
        }

        var setup = await refData.QuotationTypeAsync(t.QuotationTypeId, ct);
        t.QuotationTypeId = setup.Id;
        setup.Clean(t);
        var codes = (await refData.AllAsync<ChargeCode>(ct)).ToDictionary(c => c.ChargeCodeId!.Value);
        var services = await refData.ServiceTypesAsync(ct);
        QuoteTemplates.Normalise(b, services.ToDictionary(s => s.Key, s => s.Value.ServiceCode));
        foreach (var l in b.Legs)
        {
            if (!services.TryGetValue(l.Leg.ServiceTypeId, out var st)) throw new BusinessRuleException("Unknown service type.");
            setup.EnsureOffers(st);
            // the detail is checked by filling a scratch row with it
            if (LegDetails.For(st, 0, 0, t.Direction) is { } scratch) LegDetails.ApplyTemplateJson(scratch, l.Leg.DetailJson);
            if (l.Charges.Any(c => c.ChargeCodeId == 0)) throw new BusinessRuleException($"{st.ServiceName}: choose a charge code on every charge line.");
            if (l.Equipment.Any(e => e.EquipmentTypeId == 0)) throw new BusinessRuleException($"{st.ServiceName}: choose the equipment on every equipment line.");
            // someone who cannot see costs cannot correct them either; the quote made from the template checks them again
            if (user.CanSeeBuyRates)
                foreach (var c in l.Charges) QuoteCalculator.EnsureBuyCurrency(c.BuyRate, c.BuyCurrencyId, c.Description ?? $"{st.ServiceName}, charge line {c.SeqNo}");
            foreach (var c in l.Charges)
            {
                c.Basis = await edit.CheckChargeLineAsync(c.ChargeCodeId, c.ChargeSide, c.EquipmentTypeId, c.Basis, ct);
                setup.EnsureOffers(codes[c.ChargeCodeId]);
                c.RatePeriod = setup.PeriodFor(c.RatePeriod);
                if (setup.ProviderCosts.Count == 0) continue;
                var isProviderCost = setup.ProviderCosts.Contains(c.ChargeCodeId);
                ManagedPricing.EnsureFits(c.Description ?? $"{setup.NameOf(st)}, charge line {c.SeqNo}", isProviderCost, t.PriceModel, c.Basis, c.RatePeriod, c.BuyRate, c.SellRate);
                if (isProviderCost && t.PriceModel == PriceModel.OpenBook)
                    (c.SellRate, c.SellCurrencyId, c.SellMinAmount) = c.BuyRate is null ? (null, null, null) : (c.BuyRate, c.BuyCurrencyId, c.BuyMinAmount);
            }
        }

        await headers.SaveAsync(t, user.UserId, ct); // refuses a stale row version before anything is replaced
        var id = t.QuoteTemplateId!.Value;
        await templates.ClearContentAsync(id, user.UserId, ct);
        foreach (var l in b.Legs)
        {
            l.Leg.TemplateLegId = null;
            l.Leg.QuoteTemplateId = id;
            var legId = (await templateLegs.SaveAsync(l.Leg, user.UserId, ct)).TemplateLegId!.Value;
            foreach (var e in l.Equipment)
            {
                (e.TemplateEquipmentId, e.TemplateLegId, e.QuoteTemplateId) = (null, legId, id);
                await templateEquipment.SaveAsync(e, user.UserId, ct);
            }
            foreach (var c in l.Charges)
            {
                (c.TemplateChargeId, c.TemplateLegId, c.QuoteTemplateId) = (null, legId, id);
                await templateCharges.SaveAsync(c, user.UserId, ct);
            }
        }
        foreach (var term in b.Terms)
        {
            (term.TemplateTermId, term.QuoteTemplateId) = (null, id);
            await templateTerms.SaveAsync(term, user.UserId, ct);
        }
    }

    // ------------------------------------------------------------------ use

    /// <summary>The template for a new quote, checked against the quote's entity and customer.</summary>
    public async Task<TemplateBundle> GetForQuoteAsync(long id, long legalEntityId, long customerId, CancellationToken ct = default)
    {
        var b = await RequireAsync(id, await currentUser.GetAsync(ct), ct);
        var t = b.Template;
        if (!t.IsActive) throw new BusinessRuleException($"Template '{t.TemplateName}' is archived.");
        if (t.LegalEntityId is { } entity && entity != legalEntityId) throw new BusinessRuleException($"Template '{t.TemplateName}' belongs to another legal entity.");
        if (t.CustomerId is { } customer && customer != customerId) throw new BusinessRuleException($"Template '{t.TemplateName}' is for another customer.");
        return b;
    }

    /// <summary>
    /// Copies the template's services (those in <paramref name="serviceIds"/>), containers, charges and terms into a new draft
    /// version. Lines the master data no longer allows are left out and reported, so one retired code does not block the quote.
    /// Runs inside the caller's transaction.
    /// </summary>
    public async Task<TemplateApplied> ApplyAsync(TemplateBundle b, QuoteVersion version, long optionId, string direction,
        IReadOnlySet<long> serviceIds, long userId, CancellationToken ct = default)
    {
        var versionId = version.QuoteVersionId!.Value;
        var services = await refData.ServiceTypesAsync(ct);
        var codes = (await refData.AllAsync<ChargeCode>(ct)).ToDictionary(c => c.ChargeCodeId!.Value);
        var warnings = new List<string>();
        var newLegs = new Dictionary<int, QuoteLeg>();
        long? freightLegId = null;
        var hasPrices = false;
        var seq = 0;

        foreach (var l in b.Legs.Where(l => serviceIds.Contains(l.Leg.ServiceTypeId)))
        {
            var st = services[l.Leg.ServiceTypeId];
            var leg = await quoteLegs.SaveAsync(new QuoteLeg
            {
                QuoteVersionId = versionId, QuoteOptionId = optionId, SeqNo = ++seq, ServiceTypeId = l.Leg.ServiceTypeId,
                OriginLocationId = l.Leg.OriginLocationId, DestinationLocationId = l.Leg.DestinationLocationId,
                PickupAddress = l.Leg.PickupAddress, DeliveryAddress = l.Leg.DeliveryAddress,
                ResponsibilitySide = l.Leg.ResponsibilitySide, EstTransitDays = l.Leg.EstTransitDays,
                PreferredVendorId = l.Leg.PreferredVendorId, IssueHouseDoc = l.Leg.IssueHouseDoc, HouseDocType = l.Leg.HouseDocType,
                MasterDocType = l.Leg.MasterDocType, ConsolidationType = l.Leg.ConsolidationType, Remarks = l.Leg.Remarks
            }, userId, ct);
            var legId = leg.QuoteLegId!.Value;
            newLegs[l.Leg.SeqNo] = leg;
            if (st.ModeGroup is "AIR" or "OCEAN" or "RAIL") freightLegId ??= legId;

            if (LegDetails.For(st, legId, versionId, direction) is { } detail)
            {
                var declaration = (detail as LegCustoms)?.DeclarationType;
                LegDetails.ApplyTemplateJson(detail, l.Leg.DetailJson);
                // an import template used for an export must not keep the import declaration
                if (detail is LegCustoms customs && b.Template.Direction is { } d && d != direction) customs.DeclarationType = declaration!;
                await edit.SaveLegDetailAsync(detail, userId, ct);
            }

            foreach (var e in l.Equipment)
                await quoteEquipment.SaveAsync(new LegEquipment
                {
                    QuoteLegId = legId, QuoteVersionId = versionId, EquipmentTypeId = e.EquipmentTypeId, Quantity = e.Quantity, Ownership = e.Ownership
                }, userId, ct);

            foreach (var c in l.Charges)
            {
                try
                {
                    await edit.AddChargeAsync(QuoteTemplates.ToCharge(c, b.Template.TemplateName, legId, versionId, version.QuoteCurrencyId), userId, ct);
                    hasPrices |= c.SellRate is not null || c.BuyRate is not null;
                }
                catch (BusinessRuleException ex)
                {
                    warnings.Add($"{st.ServiceName}: '{c.Description ?? codes[c.ChargeCodeId].ChargeName}' was left out. {ex.Message}");
                }
            }
        }

        foreach (var l in b.Legs.Where(l => l.Leg.ServesSeqNo is not null))
        {
            if (!newLegs.TryGetValue(l.Leg.SeqNo, out var leg) || !newLegs.TryGetValue(l.Leg.ServesSeqNo!.Value, out var parent)) continue;
            leg.ParentLegId = parent.QuoteLegId;
            await quoteLegs.SaveAsync(leg, userId, ct);
        }

        var library = (await refData.AllAsync<TermTemplate>(ct)).ToDictionary(t => t.TermTemplateId!.Value);
        foreach (var term in b.Terms)
        {
            var source = term.TermTemplateId is { } id ? library.GetValueOrDefault(id) : null;
            if (source?.ServiceTypeId is { } onlyFor && !serviceIds.Contains(onlyFor)) continue;
            if (term.TermText is null && source is not { IsActive: true })
            {
                warnings.Add($"Term '{source?.TermCode}' was left out because it is no longer in use.");
                continue;
            }
            await quoteTerms.SaveAsync(new QuoteTerm
            {
                QuoteVersionId = versionId, TermTemplateId = term.TermTemplateId, TermCategory = term.TermCategory ?? source?.TermCategory,
                TermText = term.TermText ?? source!.TermText, SortNo = term.SortNo
            }, userId, ct);
        }
        return new TemplateApplied(seq, freightLegId, hasPrices, warnings);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<TemplateBundle> RequireAsync(long id, CurrentUser user, CancellationToken ct)
    {
        user.Require(AppFunctions.Template, PermissionAction.View);
        var b = await templates.GetBundleAsync(id, ct);
        return b is not null && QuoteTemplates.CanSee(b.Template, user) ? b : throw new NotFoundException("Template not found.");
    }

    private static void EnsureCanEdit(QuoteTemplate t, CurrentUser user)
    {
        if (!QuoteTemplates.CanEdit(t, user))
            throw new ForbiddenException("Your role cannot change this template. Copy it to your own templates instead.");
    }

    private async Task<Dictionary<long, string>> ServiceCodesAsync(CancellationToken ct) =>
        (await refData.ServiceTypesAsync(ct)).ToDictionary(s => s.Key, s => s.Value.ServiceCode);
}
