// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_AIR", "CRM_QUOTE_PKG", "LEG_AIR", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegAir : AuditedEntity
{
    [CrmKey] public long? LegAirId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? AirlineId { get; set; }
    [MaxLength(200)] public string? Routing { get; set; }
    [MaxLength(20), AllowedValues("EXPRESS", "STANDARD", "DEFERRED", "CONSOLIDATION")] public string? ServiceLevel { get; set; }
    public decimal VolumetricDivisor { get; set; }
    public decimal? ActualWeightKg { get; set; }
    public decimal? VolumeWeightKg { get; set; }
    public decimal? ChargeableWeightKg { get; set; }
    [MaxLength(10)] public string? WeightBreak { get; set; }
}
