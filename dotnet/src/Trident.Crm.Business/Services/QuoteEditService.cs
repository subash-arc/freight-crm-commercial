using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>
/// Saves and deletes the parts of a draft version (options, cargo, legs, leg details, equipment, customs lines,
/// charges, terms). The database refuses changes to anything but a DRAFT; this service adds the checks that need
/// context: the row belongs to the version in the URL, and charge defaults come from the charge-code master.
/// </summary>
public sealed class QuoteEditService(IServiceProvider sp, QuoteAccess access, ReferenceData refData)
{
    private readonly Dictionary<long, (QuotationTypeSetup Setup, string? PriceModel)> _typeOfVersion = new();

    /// <summary>URL segment → entity type for the version's child collections.</summary>
    public static readonly IReadOnlyDictionary<string, Type> Parts = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
    {
        ["options"] = typeof(QuoteOption),
        ["cargo"] = typeof(QuoteCargoLine),
        ["legs"] = typeof(QuoteLeg),
        ["air"] = typeof(LegAir),
        ["ocean"] = typeof(LegOcean),
        ["road"] = typeof(LegRoad),
        ["rail"] = typeof(LegRail),
        ["customs"] = typeof(LegCustoms),
        ["customs-lines"] = typeof(LegCustomsLine),
        ["courier"] = typeof(LegCourier),
        ["warehouse"] = typeof(LegWarehouse),
        ["equipment"] = typeof(LegEquipment),
        ["charges"] = typeof(QuoteCharge),
        ["terms"] = typeof(QuoteTerm)
    };

    /// <summary>Edit the version's own fields. Identity fields (quote, number, parent) cannot be changed.</summary>
    public async Task<QuoteVersion> SaveVersionAsync(QuoteVersion v, CancellationToken ct = default)
    {
        var (user, header) = await access.RequireForVersionAsync(v.QuoteVersionId ?? 0, AppFunctions.Quote, PermissionAction.Edit, ct);
        var repo = sp.GetRequiredService<ICrudRepository<QuoteVersion>>();
        var current = await repo.GetAsync(v.QuoteVersionId ?? 0, ct) ?? throw new NotFoundException("Quote version not found.");
        v.QuoteHeaderId = current.QuoteHeaderId;
        v.VersionNo = current.VersionNo;
        v.ParentVersionId = current.ParentVersionId;
        v.RevisionReason ??= current.RevisionReason;
        v.FxSnapshotId = current.FxSnapshotId; // changed only by refresh-fx
        (await QuotationTypeOfAsync(current.QuoteVersionId!.Value, ct)).Setup.Clean(v);
        if (v.ValidTo < v.ValidFrom) throw new BusinessRuleException("Valid to must be on or after valid from.");
        var saved = await repo.SaveAsync(v, user.UserId, ct);
        if (!user.Can(AppFunctions.QuoteCost, PermissionAction.View, header.LegalEntityId)) QuotePermissions.HideCost(saved);
        return saved;
    }

    public async Task<T> SaveAsync<T>(long versionId, T part, CancellationToken ct = default) where T : AuditedEntity, new()
    {
        var (user, header) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        var prop = typeof(T).GetProperty("QuoteVersionId", BindingFlags.Public | BindingFlags.Instance)
                   ?? throw new InvalidOperationException($"{typeof(T).Name} is not part of a quote version.");
        var given = (long?)Convert.ToInt64(prop.GetValue(part) ?? 0L);
        if (given != 0 && given != versionId) throw new BusinessRuleException("The record belongs to another quote version.");
        prop.SetValue(part, versionId);

        var repo = sp.GetRequiredService<ICrudRepository<T>>();
        T? stored = null;
        if (EntityMap.For<T>().Key.Property.GetValue(part) is long id)
        {
            stored = await repo.GetAsync(id, ct) ?? throw new NotFoundException("Record not found.");
            if (Convert.ToInt64(prop.GetValue(stored)) != versionId) throw new BusinessRuleException("The record belongs to another quote version.");
        }
        var seesCost = user.Can(AppFunctions.QuoteCost, PermissionAction.View, header.LegalEntityId);
        QuotePermissions.ProtectCost(part, stored, seesCost, user.Can(AppFunctions.QuoteCost, PermissionAction.Edit, header.LegalEntityId));

        if (part is QuoteCharge charge) await ApplyChargeDefaultsAsync(charge, ct);
        if (part is QuoteLeg changed) await CheckServiceOfferedAsync(changed, ct);

        var isNewLeg = part is QuoteLeg { QuoteLegId: null };
        var saved = await repo.SaveAsync(part, user.UserId, ct);
        if (isNewLeg && saved is QuoteLeg leg) await CreateLegDetailAsync(leg, user.UserId, ct);
        if (!seesCost) QuotePermissions.HideCost(saved);
        return saved;
    }

    /// <summary>The quotation type of the quote a version belongs to, and the price model of the version.</summary>
    private async Task<(QuotationTypeSetup Setup, string? PriceModel)> QuotationTypeOfAsync(long versionId, CancellationToken ct)
    {
        if (_typeOfVersion.TryGetValue(versionId, out var hit)) return hit;
        var version = await sp.GetRequiredService<ICrudRepository<QuoteVersion>>().GetAsync(versionId, ct) ?? throw new NotFoundException("Quote version not found.");
        var header = await sp.GetRequiredService<ICrudRepository<QuoteHeader>>().GetAsync(version.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");
        return _typeOfVersion[versionId] = (await refData.QuotationTypeAsync(header.QuotationTypeId, ct), version.PriceModel);
    }

    /// <summary>A leg may only take a service its quotation type offers. A leg that already has the service stays editable.</summary>
    private async Task CheckServiceOfferedAsync(QuoteLeg leg, CancellationToken ct)
    {
        if (!(await refData.ServiceTypesAsync(ct)).TryGetValue(leg.ServiceTypeId, out var st)) throw new BusinessRuleException("Unknown service type.");
        var (setup, _) = await QuotationTypeOfAsync(leg.QuoteVersionId, ct);
        if (setup.Offers(st)) return;
        var before = leg.QuoteLegId is { } id ? await sp.GetRequiredService<ICrudRepository<QuoteLeg>>().GetAsync(id, ct) : null;
        if (before?.ServiceTypeId != leg.ServiceTypeId) setup.EnsureOffers(st);
    }

    /// <summary>A new leg gets its empty mode-detail row (air, ocean, road, rail, courier, warehouse, customs) so the editor can fill it in.</summary>
    private async Task CreateLegDetailAsync(QuoteLeg leg, long userId, CancellationToken ct)
    {
        var types = await refData.ServiceTypesAsync(ct);
        if (!types.TryGetValue(leg.ServiceTypeId, out var st)) throw new BusinessRuleException("Unknown service type.");
        string? direction = null;
        if (st.ModeGroup == "CUSTOMS")
        {
            var version = await sp.GetRequiredService<ICrudRepository<QuoteVersion>>().GetAsync(leg.QuoteVersionId, ct);
            var header = version is null ? null : await sp.GetRequiredService<ICrudRepository<QuoteHeader>>().GetAsync(version.QuoteHeaderId, ct);
            direction = header?.Direction;
        }
        if (LegDetails.For(st, leg.QuoteLegId!.Value, leg.QuoteVersionId, direction) is { } detail)
            await SaveLegDetailAsync(detail, userId, ct);
    }

    internal async Task SaveLegDetailAsync(object detail, long userId, CancellationToken ct)
    {
        switch (detail)
        {
            case LegAir d: await sp.GetRequiredService<ICrudRepository<LegAir>>().SaveAsync(d, userId, ct); break;
            case LegOcean d: await sp.GetRequiredService<ICrudRepository<LegOcean>>().SaveAsync(d, userId, ct); break;
            case LegRoad d: await sp.GetRequiredService<ICrudRepository<LegRoad>>().SaveAsync(d, userId, ct); break;
            case LegRail d: await sp.GetRequiredService<ICrudRepository<LegRail>>().SaveAsync(d, userId, ct); break;
            case LegCourier d: await sp.GetRequiredService<ICrudRepository<LegCourier>>().SaveAsync(d, userId, ct); break;
            case LegWarehouse d: await sp.GetRequiredService<ICrudRepository<LegWarehouse>>().SaveAsync(d, userId, ct); break;
            case LegCustoms d: await sp.GetRequiredService<ICrudRepository<LegCustoms>>().SaveAsync(d, userId, ct); break;
        }
    }

    public async Task DeleteAsync<T>(long versionId, long id, int rowVersion, CancellationToken ct = default) where T : AuditedEntity, new()
    {
        var (user, _) = await access.RequireForVersionAsync(versionId, AppFunctions.Quote, PermissionAction.Edit, ct);
        var repo = sp.GetRequiredService<ICrudRepository<T>>();
        var existing = await repo.GetAsync(id, ct) ?? throw new NotFoundException("Record not found.");
        var owner = Convert.ToInt64(typeof(T).GetProperty("QuoteVersionId")!.GetValue(existing));
        if (owner != versionId) throw new BusinessRuleException("The record belongs to another quote version.");
        await repo.DeleteAsync(id, rowVersion, user.UserId, ct);
    }

    /// <summary>
    /// Adds a prepared line (from a template) with the same checks and defaults as a typed one, but keeps the billing
    /// behaviour it carries even where the charge code has another default.
    /// </summary>
    internal async Task<QuoteCharge> AddChargeAsync(QuoteCharge c, long userId, CancellationToken ct)
    {
        await ApplyChargeDefaultsAsync(c, ct, keepBilling: true);
        return await sp.GetRequiredService<ICrudRepository<QuoteCharge>>().SaveAsync(c, userId, ct);
    }

    /// <summary>
    /// The rules every charge line follows, on a quote or a template: the side is given when the code needs one, and a size
    /// goes with its own unit. Returns the unit, filled in from the size when it was left empty.
    /// </summary>
    internal async Task<string?> CheckChargeLineAsync(long chargeCodeId, string? side, long? equipmentTypeId, string? basis, CancellationToken ct)
    {
        var code = (await refData.AllAsync<ChargeCode>(ct)).FirstOrDefault(x => x.ChargeCodeId == chargeCodeId)
                   ?? throw new BusinessRuleException("Unknown charge code.");
        if (code.IsSideRequired && string.IsNullOrEmpty(side))
            throw new BusinessRuleException($"{code.ChargeName}: choose origin or destination.");
        if (equipmentTypeId is not { } sizeId) return basis;

        var size = (await refData.AllAsync<EquipmentType>(ct)).FirstOrDefault(e => e.EquipmentTypeId == sizeId)
                   ?? throw new BusinessRuleException("Unknown container or truck size.");
        var sizeBasis = ChargeUnits.BasisFor(size)
                        ?? throw new BusinessRuleException($"{size.EquipmentCode} cannot be used as a charge unit.");
        if (!string.IsNullOrEmpty(basis) && basis != sizeBasis)
            throw new BusinessRuleException($"A size ({size.EquipmentCode}) goes with the unit {sizeBasis}, not {basis}.");
        return sizeBasis;
    }

    private async Task ApplyChargeDefaultsAsync(QuoteCharge c, CancellationToken ct, bool keepBilling = false)
    {
        var code = (await refData.AllAsync<ChargeCode>(ct)).FirstOrDefault(x => x.ChargeCodeId == c.ChargeCodeId)
                   ?? throw new BusinessRuleException("Unknown charge code.");
        if (c.QuoteChargeId is null && !code.IsActive)
            throw new BusinessRuleException($"Charge code {code.Code} is no longer in use.");
        var (setup, priceModel) = await QuotationTypeOfAsync(c.QuoteVersionId, ct);
        var before = c.QuoteChargeId is { } id ? await sp.GetRequiredService<ICrudRepository<QuoteCharge>>().GetAsync(id, ct) : null;
        if (!setup.Offers(code) && before?.ChargeCodeId != c.ChargeCodeId) setup.EnsureOffers(code);
        c.Basis = await CheckChargeLineAsync(c.ChargeCodeId, c.ChargeSide, c.EquipmentTypeId, c.Basis, ct) ?? "";
        c.RatePeriod = setup.PeriodFor(c.RatePeriod);
        QuoteCalculator.EnsureBuyCurrency(c.BuyRate, c.BuyCurrencyId, c.Description ?? code.ChargeName);
        if (string.IsNullOrEmpty(c.Basis)) c.Basis = setup.BasisFor(c.ChargeCodeId) ?? code.DefaultBasis ?? await ServiceBasisAsync(c.QuoteLegId, ct);

        // origin and destination charges follow the side chosen on the line; the rest take the code's category
        if (!string.IsNullOrEmpty(c.ChargeSide) && code.ChargeCategory is "ORIGIN" or "DESTINATION") c.ChargeCategory = c.ChargeSide;
        else if (string.IsNullOrEmpty(c.ChargeCategory)) c.ChargeCategory = code.ChargeCategory;
        // a new line takes the charge code's billing behaviour unless the user picked a non-default one
        if (string.IsNullOrEmpty(c.BillingBehaviour) || (!keepBilling && c.QuoteChargeId is null && c.BillingBehaviour == BillingBehaviour.Margin))
            c.BillingBehaviour = code.DefaultBilling;
        c.IsPassThrough = c.IsPassThrough || code.IsPassThrough;
        c.TaxCodeId ??= code.DefaultTaxCodeId;
        if (c.BillingBehaviour is BillingBehaviour.AtCost or BillingBehaviour.Disbursement && c.SellRate is null && c.BuyRate is not null)
        {
            c.SellRate = c.BuyRate;              // at cost: sell what we pay
            c.SellCurrencyId = c.BuyCurrencyId!.Value;
        }
        // on an open-book line the sell rate came from the buy rate, so removing the buy rate removes both
        if (priceModel == PriceModel.OpenBook && c.BuyRate is null && before?.BuyRate is not null && c.SellRate == before.SellRate) c.SellRate = null;
        ManagedPricing.ApplyToLine(c, priceModel, setup.ProviderCosts);
    }

    /// <summary>The usual unit of the leg's service (container for FCL, W/M for LCL, chargeable kg for air...).</summary>
    private async Task<string> ServiceBasisAsync(long legId, CancellationToken ct)
    {
        var leg = await sp.GetRequiredService<ICrudRepository<QuoteLeg>>().GetAsync(legId, ct)
                  ?? throw new NotFoundException("Service leg not found.");
        var types = await refData.ServiceTypesAsync(ct);
        return types.TryGetValue(leg.ServiceTypeId, out var st) && st.DefaultBasis is { } basis ? basis : ChargeUnits.DefaultBasis;
    }
}
