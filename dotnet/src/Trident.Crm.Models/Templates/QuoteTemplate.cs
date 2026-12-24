// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Templates;

[CrmTable("CRM_QUOTE_TEMPLATE", "CRM_TEMPLATE_PKG", "QUOTE_TEMPLATE", HasActiveFilter = true)]
public partial class QuoteTemplate : AuditedEntity
{
    [CrmKey] public long? QuoteTemplateId { get; set; }
    [Required, MaxLength(150)] public string TemplateName { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
    [Required, MaxLength(20), AllowedValues("STANDARD", "CUSTOM")] public string TemplateScope { get; set; } = "CUSTOM";
    public long? OwnerUserId { get; set; }
    public long? LegalEntityId { get; set; }
    public long? CustomerId { get; set; }
    [MaxLength(20), AllowedValues(null, "SPOT", "CONTRACT", "TENDER")] public string? QuoteType { get; set; }
    public long QuotationTypeId { get; set; }
    [MaxLength(20), AllowedValues(null, "IMPORT", "EXPORT", "CROSS_TRADE", "DOMESTIC")] public string? Direction { get; set; }
    [MaxLength(200)] public string? ServiceScope { get; set; }
    public long? QuoteCurrencyId { get; set; }
    public long? IncotermId { get; set; }
    [MaxLength(200)] public string? IncotermPlace { get; set; }
    public int? ValidityDays { get; set; }
    public int? PaymentTermsDays { get; set; }
    [Range(1, 240)] public int? TermMonths { get; set; }
    [MaxLength(20), AllowedValues(null, "OPEN_BOOK", "FIXED_PRICE")] public string? PriceModel { get; set; }
    [MaxLength(1000)] public string? ManagementScope { get; set; }
    [MaxLength(2000)] public string? Remarks { get; set; }
    public bool IsActive { get; set; } = true;
}
