// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_COURIER", "CRM_QUOTE_PKG", "LEG_COURIER", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegCourier : AuditedEntity
{
    [CrmKey] public long? LegCourierId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    [Required, MaxLength(20), AllowedValues("DOCUMENT", "PARCEL", "HEAVY")] public string ProductType { get; set; } = "";
    public long? CourierId { get; set; }
    [MaxLength(10)] public string? ZoneCode { get; set; }
    [MaxLength(20), AllowedValues(null, "SAME_DAY", "NEXT_DAY", "STANDARD")] public string? DeliverySpeed { get; set; }
    public decimal? IncludedWeightKg { get; set; }
    public int? AttemptsIncluded { get; set; }
    public bool CashOnDelivery { get; set; }
    public decimal VolumetricDivisor { get; set; }
    public decimal? ChargeableWeightKg { get; set; }
    [Required, MaxLength(10), AllowedValues("DAP", "DDP")] public string DeliveryTerms { get; set; } = "DAP";
    public decimal? DutyRiskBufferPct { get; set; }
}
