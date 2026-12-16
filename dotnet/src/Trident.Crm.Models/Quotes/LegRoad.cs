// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_ROAD", "CRM_QUOTE_PKG", "LEG_ROAD", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegRoad : AuditedEntity
{
    [CrmKey] public long? LegRoadId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? TruckTypeId { get; set; }
    [MaxLength(200)] public string? BorderCrossings { get; set; }
    public bool TransitPermitRequired { get; set; }
    public decimal? DistanceKm { get; set; }
    public int DropCount { get; set; }
    public bool IsGroupage { get; set; }
}
