// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_OCEAN", "CRM_QUOTE_PKG", "LEG_OCEAN", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegOcean : AuditedEntity
{
    [CrmKey] public long? LegOceanId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? CarrierId { get; set; }
    public long? PolId { get; set; }
    public long? PodId { get; set; }
    public long? FinalDeliveryId { get; set; }
    public long? TranshipmentPortId { get; set; }
    [MaxLength(50)] public string? ServiceContractNo { get; set; }
    public int? FreeDaysDetention { get; set; }
    public int? FreeDaysDemurrage { get; set; }
    public int? FreeDaysCombined { get; set; }
    public decimal? RevenueTons { get; set; }
    [MaxLength(50)] public string? SailingFrequency { get; set; }
    [MaxLength(200)] public string? CutoffNote { get; set; }
}
