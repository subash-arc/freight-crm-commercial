// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_OPTION", "CRM_QUOTE_PKG", "QUOTE_OPTION", Parent = "QUOTE_VERSION_ID", Deletable = true)]
public partial class QuoteOption : AuditedEntity
{
    [CrmKey] public long? QuoteOptionId { get; set; }
    public long QuoteVersionId { get; set; }
    [Required, MaxLength(2)] public string OptionCode { get; set; } = "";
    [MaxLength(200)] public string? OptionLabel { get; set; }
    public int? TransitDays { get; set; }
    [MaxLength(500)] public string? RoutingSummary { get; set; }
    public bool IsSelected { get; set; }
    public int SortNo { get; set; }
    public decimal? TotalBuyBase { get; set; }
    public decimal? TotalSellBase { get; set; }
    public decimal? MarginBase { get; set; }
    public decimal? MarginPct { get; set; }
}
