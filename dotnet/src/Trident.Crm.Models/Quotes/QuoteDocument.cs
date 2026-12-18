// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_DOCUMENT", "CRM_QUOTE_PKG", "QUOTE_DOCUMENT", Parent = "QUOTE_VERSION_ID")]
public partial class QuoteDocument : AuditedEntity
{
    [CrmKey] public long? QuoteDocumentId { get; set; }
    public long QuoteVersionId { get; set; }
    [Required, MaxLength(20), AllowedValues("QUOTE_PDF", "ACCEPTANCE", "CUSTOMER_EMAIL", "OTHER")] public string DocType { get; set; } = "";
    [Required, MaxLength(500)] public string FileRef { get; set; } = "";
    [MaxLength(500)] public string? SentTo { get; set; }
    public DateTime? SentAt { get; set; }
}
