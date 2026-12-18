// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_STATUS_HISTORY", "CRM_QUOTE_PKG", "QUOTE_STATUS_HISTORY", Parent = "QUOTE_HEADER_ID")]
public partial class QuoteStatusHistory : AuditedEntity
{
    [CrmKey] public long? QuoteStatusHistoryId { get; set; }
    public long QuoteHeaderId { get; set; }
    public long? QuoteVersionId { get; set; }
    [Required, MaxLength(10), AllowedValues("HEADER", "VERSION")] public string StatusLevel { get; set; } = "";
    [MaxLength(20)] public string? FromStatus { get; set; }
    [Required, MaxLength(20)] public string ToStatus { get; set; } = "";
    public DateTime ChangedAt { get; set; }
    [MaxLength(1000)] public string? Remarks { get; set; }
}
