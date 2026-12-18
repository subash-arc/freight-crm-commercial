// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_RAIL", "CRM_QUOTE_PKG", "LEG_RAIL", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegRail : AuditedEntity
{
    [CrmKey] public long? LegRailId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? RailOperatorId { get; set; }
    public long? OriginTerminalId { get; set; }
    public long? DestTerminalId { get; set; }
    [MaxLength(50)] public string? WagonType { get; set; }
}
