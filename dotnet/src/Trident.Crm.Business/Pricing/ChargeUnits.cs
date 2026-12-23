using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Pricing;

/// <summary>
/// The unit (UOM) of a charge is its basis plus, for containers and trucks, the size: "40HC" is
/// PER_CONTAINER + the 40HC equipment type. This keeps one charge code for all sizes.
/// </summary>
public static class ChargeUnits
{
    public const string PerContainer = "PER_CONTAINER";
    public const string PerTruck = "PER_TRUCK";
    public const string DefaultBasis = "PER_SHIPMENT";

    private static readonly HashSet<string> Bases = new(StringComparer.OrdinalIgnoreCase)
    {
        "PER_SHIPMENT", PerContainer, "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", PerTruck,
        "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON",
        "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM"
    };

    /// <summary>The basis a container or truck size is charged by; null for other equipment (e.g. air ULDs).</summary>
    public static string? BasisFor(EquipmentType equipment) => equipment.EquipmentClass switch
    {
        "CONTAINER" => PerContainer,
        "TRUCK" => PerTruck,
        _ => null
    };

    /// <summary>
    /// Reads a unit as written in a rate sheet: an equipment code (40HC) or a basis with or without "PER_" (KG, PER_BL).
    /// Returns null when it is neither.
    /// </summary>
    public static (string? EquipmentCode, string Basis)? Parse(string uom, IEnumerable<EquipmentType> equipment)
    {
        var text = uom.Trim();
        var size = equipment.FirstOrDefault(e => string.Equals(e.EquipmentCode, text, StringComparison.OrdinalIgnoreCase));
        if (size is not null) return BasisFor(size) is { } b ? (size.EquipmentCode, b) : null;
        var basis = text.Replace(' ', '_').ToUpperInvariant();
        if (Bases.Contains(basis)) return (null, basis);
        return Bases.Contains("PER_" + basis) ? (null, "PER_" + basis) : null;
    }

    /// <summary>
    /// Containers or trucks on the leg that a charge applies to: all of them without a size, otherwise only that size
    /// (zero when the leg carries other sizes only). Null when the leg lists none, so a typed quantity is kept.
    /// </summary>
    public static decimal? CountOnLeg(QuoteCharge charge, IEnumerable<LegEquipment> legEquipment,
        IReadOnlyDictionary<long, EquipmentType> equipment)
    {
        var sameClass = legEquipment.Where(e => BasisFor(equipment[e.EquipmentTypeId]) == charge.Basis).ToList();
        if (sameClass.Sum(e => e.Quantity) <= 0) return null;
        return sameClass.Where(e => charge.EquipmentTypeId is null || e.EquipmentTypeId == charge.EquipmentTypeId).Sum(e => e.Quantity);
    }
}
