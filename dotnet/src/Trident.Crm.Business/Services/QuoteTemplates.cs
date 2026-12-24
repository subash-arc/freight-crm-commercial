using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Business.Services;

/// <summary>Template rules that need no database: who may see and change a template, and what a template keeps of a quote.</summary>
public static class QuoteTemplates
{
    // the quantity of these units comes from the shipment, not from the template
    private static readonly HashSet<string> CargoUnits =
        ["PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", ChargeBasis.PctOfValue, ChargeBasis.PctOfFreight];

    public static bool CanSee(QuoteTemplate t, CurrentUser u) =>
        t.OwnerUserId == u.UserId || CanManage(t.LegalEntityId, u)
        || (t.TemplateScope == TemplateScope.Standard
            && (t.LegalEntityId is null || t.LegalEntityId == u.LegalEntityId || u.Roles.Any(r => r.LegalEntityId == t.LegalEntityId)));

    /// <summary>Own templates, or every template of the legal entity for a role that maintains the standard ones.</summary>
    public static bool CanEdit(QuoteTemplate t, CurrentUser u) =>
        (t.OwnerUserId == u.UserId && u.Can(AppFunctions.Template, PermissionAction.Edit)) || CanManage(t.LegalEntityId, u);

    /// <summary>May maintain standard templates in the entity (in any entity for a template shared by all).</summary>
    public static bool CanManage(long? legalEntityId, CurrentUser u) =>
        u.Can(AppFunctions.TemplateStandard, PermissionAction.Edit, legalEntityId);

    /// <summary>
    /// Turns a quote version into a template: the selected option's services, containers, charges and the terms.
    /// Shipment data (cargo, HS lines, dates, quantities by weight) stays behind, and so does customer data unless
    /// the template is for that customer.
    /// </summary>
    public static TemplateBundle FromVersion(QuoteHeader header, QuoteVersionBundle b, TemplateFromVersionRequest req,
        IReadOnlyDictionary<long, string> libraryTerms, IReadOnlyDictionary<long, string> serviceCodes)
    {
        var option = b.Options.FirstOrDefault(o => o.IsSelected) ?? b.Options.OrderBy(o => o.SortNo).FirstOrDefault();
        var legs = b.Legs.Where(l => l.QuoteOptionId == option?.QuoteOptionId).OrderBy(l => l.SeqNo).ToList();
        var seqOf = legs.Select((l, i) => (Id: l.QuoteLegId!.Value, Seq: i + 1)).ToDictionary(x => x.Id, x => x.Seq);
        var details = b.Air.Select(d => (d.QuoteLegId, Row: (object)d))
            .Concat(b.Ocean.Select(d => (d.QuoteLegId, Row: (object)d))).Concat(b.Road.Select(d => (d.QuoteLegId, Row: (object)d)))
            .Concat(b.Rail.Select(d => (d.QuoteLegId, Row: (object)d))).Concat(b.Customs.Select(d => (d.QuoteLegId, Row: (object)d)))
            .Concat(b.Courier.Select(d => (d.QuoteLegId, Row: (object)d))).Concat(b.Warehouse.Select(d => (d.QuoteLegId, Row: (object)d)))
            .ToLookup(d => d.QuoteLegId, d => d.Row);
        var validity = (b.Version.ValidTo - b.Version.ValidFrom).Days;
        var own = req.ForThisCustomer;

        return new TemplateBundle
        {
            Template = new QuoteTemplate
            {
                TemplateName = req.TemplateName, Description = req.Description, TemplateScope = req.TemplateScope,
                LegalEntityId = header.LegalEntityId, CustomerId = own ? header.CustomerId : null,
                QuoteType = header.QuoteType, QuotationTypeId = header.QuotationTypeId, Direction = header.Direction, QuoteCurrencyId = b.Version.QuoteCurrencyId,
                IncotermId = b.Version.IncotermId, IncotermPlace = own ? b.Version.IncotermPlace : null,
                ValidityDays = validity > 0 ? validity : null, PaymentTermsDays = own ? b.Version.PaymentTermsDays : null,
                TermMonths = b.Version.TermMonths, PriceModel = b.Version.PriceModel, ManagementScope = own ? b.Version.ManagementScope : null
            },
            Legs = legs.Select(l => new TemplateLegBundle
            {
                Leg = new TemplateLeg
                {
                    SeqNo = seqOf[l.QuoteLegId!.Value], ServiceTypeId = l.ServiceTypeId,
                    ServesSeqNo = l.ParentLegId is { } p && seqOf.TryGetValue(p, out var s) ? s : null,
                    OriginLocationId = l.OriginLocationId, DestinationLocationId = l.DestinationLocationId,
                    PickupAddress = own ? l.PickupAddress : null, DeliveryAddress = own ? l.DeliveryAddress : null,
                    ResponsibilitySide = l.ResponsibilitySide, EstTransitDays = l.EstTransitDays, PreferredVendorId = l.PreferredVendorId,
                    IssueHouseDoc = l.IssueHouseDoc, HouseDocType = l.HouseDocType, MasterDocType = l.MasterDocType,
                    ConsolidationType = l.ConsolidationType,
                    DetailJson = LegDetails.ToTemplateJson(details[l.QuoteLegId.Value].FirstOrDefault(), own)
                },
                Equipment = b.Equipment.Where(e => e.QuoteLegId == l.QuoteLegId)
                    .Select(e => new TemplateEquipment { EquipmentTypeId = e.EquipmentTypeId, Quantity = e.Quantity, Ownership = e.Ownership }).ToList(),
                Charges = b.Charges.Where(c => c.QuoteLegId == l.QuoteLegId).OrderBy(c => c.SeqNo)
                    .Select((c, i) => FromCharge(c, i + 1, KeepsPrice(c, req.Prices), b.Version)).ToList()
            }).ToList(),
            // unchanged library terms stay linked, so later wording changes reach the template
            Terms = b.Terms.Select(t => new TemplateTerm
            {
                TermTemplateId = t.TermTemplateId, TermCategory = t.TermCategory, SortNo = t.SortNo,
                TermText = t.TermTemplateId is { } id && libraryTerms.TryGetValue(id, out var text) && text == t.TermText ? null : t.TermText
            }).ToList()
        }.WithServiceScope(serviceCodes);
    }

    private static bool KeepsPrice(QuoteCharge c, string prices) => prices switch
    {
        TemplatePrices.All => true,
        TemplatePrices.ExceptFreight => c.ChargeCategory is not ("FREIGHT" or "SURCHARGE"),
        _ => false
    };

    private static TemplateCharge FromCharge(QuoteCharge c, int seq, bool withPrice, QuoteVersion version) => new()
    {
        SeqNo = seq, ChargeCodeId = c.ChargeCodeId, ChargeSide = c.ChargeSide, Description = c.Description, Basis = c.Basis,
        RatePeriod = c.RatePeriod, EquipmentTypeId = c.EquipmentTypeId,
        // on a contract every quantity is typed in, so it is kept, except the provider costs a fee is worked out on
        Quantity = (version.TermMonths is null && CargoUnits.Contains(c.Basis)) || (version.PriceModel is not null && c.Basis == ChargeBasis.PctOfFreight) ? 1 : c.Quantity, VendorId = c.VendorId,
        BuyRate = withPrice ? c.BuyRate : null, BuyCurrencyId = c.BuyCurrencyId, BuyMinAmount = withPrice ? c.BuyMinAmount : null,
        // a price needs its currency; a line without one follows the currency of the new quote
        SellRate = withPrice ? c.SellRate : null, SellMinAmount = withPrice ? c.SellMinAmount : null,
        SellCurrencyId = (withPrice && (c.SellRate ?? c.SellMinAmount) is not null) || c.SellCurrencyId != version.QuoteCurrencyId ? c.SellCurrencyId : null,
        BillingBehaviour = c.BillingBehaviour, PriceDisplay = c.PriceDisplay, BundleGroup = c.BundleGroup,
        ChargeStatus = c.ChargeStatus, FreightTerms = c.FreightTerms
    };

    /// <summary>The quote line a template line becomes. Template prices count as manual rates, so approval rules still apply.</summary>
    public static QuoteCharge ToCharge(TemplateCharge c, string templateName, long legId, long versionId, long quoteCurrencyId) => new()
    {
        QuoteLegId = legId, QuoteVersionId = versionId, SeqNo = c.SeqNo, ChargeCodeId = c.ChargeCodeId, ChargeSide = c.ChargeSide,
        Description = c.Description, Basis = c.Basis ?? "", RatePeriod = c.RatePeriod, EquipmentTypeId = c.EquipmentTypeId, Quantity = c.Quantity, VendorId = c.VendorId,
        BuyRate = c.BuyRate, BuyCurrencyId = c.BuyCurrencyId, BuyMinAmount = c.BuyMinAmount,
        BuySource = c.BuyRate is null ? null : "MANUAL", BuySourceRef = c.BuyRate is null ? null : SourceRef(templateName),
        SellRate = c.SellRate, SellCurrencyId = c.SellCurrencyId ?? quoteCurrencyId, SellMinAmount = c.SellMinAmount,
        SellSource = c.SellRate is null ? null : "MANUAL", SellSourceRef = c.SellRate is null ? null : SourceRef(templateName),
        BillingBehaviour = c.BillingBehaviour ?? "", PriceDisplay = c.PriceDisplay, BundleGroup = c.BundleGroup,
        ChargeStatus = c.ChargeStatus, FreightTerms = c.FreightTerms
    };

    private static string SourceRef(string templateName)
    {
        var text = "Template: " + templateName;
        return text.Length <= 100 ? text : text[..100];
    }

    /// <summary>Numbers legs, charges and links 1, 2, 3... in the order given, and refreshes the service summary.</summary>
    public static TemplateBundle Normalise(TemplateBundle b, IReadOnlyDictionary<long, string> serviceCodes)
    {
        var newSeq = b.Legs.Select((l, i) => (l.Leg.SeqNo, New: i + 1)).DistinctBy(x => x.SeqNo).ToDictionary(x => x.SeqNo, x => x.New);
        for (var i = 0; i < b.Legs.Count; i++)
        {
            var leg = b.Legs[i];
            leg.Leg.ServesSeqNo = leg.Leg.ServesSeqNo is { } s && newSeq.TryGetValue(s, out var n) && n != i + 1 ? n : null;
            leg.Leg.SeqNo = i + 1;
            for (var c = 0; c < leg.Charges.Count; c++) leg.Charges[c].SeqNo = c + 1;
        }
        return b.WithServiceScope(serviceCodes);
    }

    private static TemplateBundle WithServiceScope(this TemplateBundle b, IReadOnlyDictionary<long, string> serviceCodes)
    {
        b.Template.ServiceScope = string.Join("+", b.Legs.Select(l => serviceCodes.GetValueOrDefault(l.Leg.ServiceTypeId)).OfType<string>().Distinct());
        return b;
    }

    /// <summary>Roles that may not see buy rates do not get the cost side.</summary>
    public static void HideBuySide(TemplateBundle b)
    {
        foreach (var c in b.Legs.SelectMany(l => l.Charges))
        {
            c.BuyRate = c.BuyMinAmount = null;
            c.BuyCurrencyId = c.VendorId = null;
        }
    }

    /// <summary>Puts back the costs a user could not see, so saving the template does not wipe them.</summary>
    public static void RestoreBuySide(TemplateBundle saved, TemplateBundle stored)
    {
        var before = stored.Legs.SelectMany(l => l.Charges).ToDictionary(c => c.TemplateChargeId!.Value);
        foreach (var c in saved.Legs.SelectMany(l => l.Charges))
        {
            var old = c.TemplateChargeId is { } id ? before.GetValueOrDefault(id) : null;
            // costs belong to the charge they were entered for
            if (old?.ChargeCodeId != c.ChargeCodeId) old = null;
            (c.BuyRate, c.BuyCurrencyId, c.BuyMinAmount, c.VendorId) = (old?.BuyRate, old?.BuyCurrencyId, old?.BuyMinAmount, old?.VendorId);
        }
    }
}
