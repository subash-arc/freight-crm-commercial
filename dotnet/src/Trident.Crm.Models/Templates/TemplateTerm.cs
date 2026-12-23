// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Templates;

[CrmTable("CRM_TEMPLATE_TERM", "CRM_TEMPLATE_PKG", "TEMPLATE_TERM", Parent = "QUOTE_TEMPLATE_ID")]
public partial class TemplateTerm : AuditedEntity
{
    [CrmKey] public long? TemplateTermId { get; set; }
    public long QuoteTemplateId { get; set; }
    public long? TermTemplateId { get; set; }
    [MaxLength(20)] public string? TermCategory { get; set; }
    [MaxLength(4000)] public string? TermText { get; set; }
    public int SortNo { get; set; } = 100;
}
