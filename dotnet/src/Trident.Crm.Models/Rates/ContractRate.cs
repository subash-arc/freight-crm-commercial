// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Rates;

[CrmTable("CRM_CONTRACT_RATE", "CRM_RATE_PKG", "CONTRACT_RATE", Parent = "CONTRACT_ID", Deletable = true)]
public partial class ContractRate : AuditedEntity
{
    [CrmKey] public long? ContractRateId { get; set; }
    public long ContractId { get; set; }
    public long ServiceTypeId { get; set; }
    public long? OriginLocationId { get; set; }
    public long? DestinationLocationId { get; set; }
    public long? EquipmentTypeId { get; set; }
    [MaxLength(10)] public string? WeightBreak { get; set; }
    public long ChargeCodeId { get; set; }
    [MaxLength(20), AllowedValues("ORIGIN", "DESTINATION")] public string? ChargeSide { get; set; }
    [MaxLength(300)] public string? Description { get; set; }
    [Required, MaxLength(30), AllowedValues("PER_SHIPMENT", "PER_CONTAINER", "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", "PER_TRUCK", "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON", "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM")] public string Basis { get; set; } = "";
    [MaxLength(10), AllowedValues(null, "DAY", "WEEK", "MONTH", "ONCE")] public string? RatePeriod { get; set; }
    public decimal Rate { get; set; }
    public long CurrencyId { get; set; }
    public decimal? MinAmount { get; set; }
    public DateTime? RateValidFrom { get; set; }
    public DateTime? RateValidTo { get; set; }
    public int? FreeDays { get; set; }
    public int? TransitDays { get; set; }
    public long? RateImportBatchId { get; set; }
}
