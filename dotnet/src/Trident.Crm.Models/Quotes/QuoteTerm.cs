// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_TERM", "CRM_QUOTE_PKG", "QUOTE_TERM", Parent = "QUOTE_VERSION_ID", Deletable = true)]
public partial class QuoteTerm : AuditedEntity
{
    [CrmKey] public long? QuoteTermId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? TermTemplateId { get; set; }
    [MaxLength(20)] public string? TermCategory { get; set; }
    [Required, MaxLength(4000)] public string TermText { get; set; } = "";
    public int SortNo { get; set; }
}
