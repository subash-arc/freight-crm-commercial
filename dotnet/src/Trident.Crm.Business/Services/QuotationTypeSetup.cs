using Trident.Crm.Business.Common;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Business.Services;

/// <summary>
/// A quotation type with what it offers. A type that lists no services (or no charge codes) offers all of them under their
/// standard names, which is how Freight and customs is set up.
/// </summary>
public sealed record QuotationTypeSetup(QuotationType Type, IReadOnlyList<QuotationTypeService> Services, IReadOnlyList<QuotationTypeCharge> Charges)
{
    public const string FreightCode = "FREIGHT";
    private const string Domestic = "DOMESTIC";

    public long Id => Type.QuotationTypeId!.Value;

    public bool Offers(ServiceType st) => Services.Count == 0 || Services.Any(s => s.ServiceTypeId == st.ServiceTypeId);

    public bool Offers(ChargeCode code) => Charges.Count == 0 || Charges.Any(c => c.ChargeCodeId == code.ChargeCodeId);

    public string NameOf(ServiceType st) => Services.FirstOrDefault(s => s.ServiceTypeId == st.ServiceTypeId)?.DisplayName ?? st.ServiceName;

    public void EnsureOffers(ServiceType st)
    {
        if (!Offers(st)) throw new BusinessRuleException($"{st.ServiceName} is not offered on {Type.TypeName} quotations.");
    }

    public void EnsureOffers(ChargeCode code)
    {
        if (!Offers(code)) throw new BusinessRuleException($"{code.ChargeName} is not offered on {Type.TypeName} quotations.");
    }

    /// <summary>The unit this type usually charges the code by; null = the usual unit of the code or service.</summary>
    public string? BasisFor(long chargeCodeId) => Charges.FirstOrDefault(c => c.ChargeCodeId == chargeCodeId)?.DefaultBasis;

    /// <summary>Only freight has a direction to choose; every other type is work within the country.</summary>
    public string DirectionFor(string direction) => Type.IsFreight ? direction : Domestic;

    /// <summary>Clears what only a freight quotation has: Incoterm, shipper, consignee and notify party.</summary>
    public void Clean(QuoteVersion v)
    {
        if (Type.IsFreight) return;
        v.IncotermId = v.ShipperId = v.ConsigneeId = v.NotifyPartyId = null;
        v.IncotermPlace = null;
    }

    public void Clean(QuoteTemplate t)
    {
        if (Type.IsFreight) return;
        t.Direction = Domestic;
        t.IncotermId = null;
        t.IncotermPlace = null;
    }
}
