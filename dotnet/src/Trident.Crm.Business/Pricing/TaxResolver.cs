using Trident.Crm.Models.MasterData;

namespace Trident.Crm.Business.Pricing;

/// <summary>
/// Picks a VAT code for a charge from CRM_TAX_RULE: rules of the issuing entity's country, filtered by charge
/// category, service, place of supply and customer VAT status (NULL / ANY match everything), most specific first,
/// then lowest PRIORITY_NO. Finance must confirm the rule rows before go-live.
/// </summary>
public static class TaxResolver
{
    public const string International = "INTERNATIONAL";
    public const string Local = "LOCAL";

    public static long? Resolve(IEnumerable<TaxRule> rules, long countryId, string chargeCategory, long serviceTypeId,
        string placeOfSupply, bool customerVatRegistered)
    {
        var vat = customerVatRegistered ? "REGISTERED" : "UNREGISTERED";
        return rules
            .Where(r => r.IsActive && r.CountryId == countryId)
            .Where(r => r.ChargeCategory is null || r.ChargeCategory == chargeCategory)
            .Where(r => r.ServiceTypeId is null || r.ServiceTypeId == serviceTypeId)
            .Where(r => r.PlaceOfSupply == "ANY" || r.PlaceOfSupply == placeOfSupply)
            .Where(r => r.CustomerVatStatus == "ANY" || r.CustomerVatStatus == vat)
            .OrderByDescending(r => (r.ChargeCategory is null ? 0 : 1) + (r.ServiceTypeId is null ? 0 : 1)
                                    + (r.PlaceOfSupply == "ANY" ? 0 : 1) + (r.CustomerVatStatus == "ANY" ? 0 : 1))
            .ThenBy(r => r.PriorityNo)
            .Select(r => (long?)r.TaxCodeId)
            .FirstOrDefault();
    }

    /// <summary>
    /// Place of supply for a leg: freight that crosses a border (or a mode that is international by nature) is
    /// INTERNATIONAL; clearance, warehousing, documentation and trucking are LOCAL,
    /// and so is every mode on a DOMESTIC quote (a courier delivery inside the country, for example).
    /// </summary>
    public static string PlaceOfSupply(string modeGroup, string? direction, long? originCountryId, long? destinationCountryId)
    {
        if (originCountryId is not null && destinationCountryId is not null && originCountryId != destinationCountryId)
            return International;
        if (direction == "DOMESTIC") return Local;
        return modeGroup switch
        {
            "AIR" or "OCEAN" or "RAIL" or "COURIER" => International,
            _ => Local
        };
    }
}
