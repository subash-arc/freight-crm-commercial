// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_HEADER", "CRM_QUOTE_PKG", "QUOTE_HEADER")]
public partial class QuoteHeader : AuditedEntity
{
    [CrmKey] public long? QuoteHeaderId { get; set; }
    [Required, MaxLength(30)] public string QuoteNo { get; set; } = "";
    public long LegalEntityId { get; set; }
    public long? BranchId { get; set; }
    public long? OpportunityId { get; set; }
    public long CustomerId { get; set; }
    public long? ContactId { get; set; }
    public long? SalespersonId { get; set; }
    public long OwnerUserId { get; set; }
    [Required, MaxLength(20), AllowedValues("SPOT", "CONTRACT", "TENDER")] public string QuoteType { get; set; } = "SPOT";
    public long QuotationTypeId { get; set; }
    [Required, MaxLength(20), AllowedValues("IMPORT", "EXPORT", "CROSS_TRADE", "DOMESTIC")] public string Direction { get; set; } = "";
    [MaxLength(100)] public string? ServiceScope { get; set; }
    [MaxLength(100)] public string? CustomerRef { get; set; }
    [MaxLength(20), AllowedValues(null, "EMAIL", "PHONE", "PORTAL", "WALK_IN", "CRM", "TENDER")] public string? EnquiryChannel { get; set; }
    public DateTime? EnquiryReceivedAt { get; set; }
    [ReadOnlyColumn, Required, MaxLength(20), AllowedValues("OPEN", "IN_PREPARATION", "QUOTED", "NEGOTIATING", "WON", "HANDED_OVER", "LOST", "EXPIRED", "CANCELLED")] public string HeaderStatus { get; set; } = "OPEN";
    [ReadOnlyColumn] public long? CurrentVersionId { get; set; }
    [ReadOnlyColumn] public long? ApprovedVersionId { get; set; }
    [ReadOnlyColumn, MaxLength(30), AllowedValues(null, "PRICE", "TRANSIT_TIME", "SERVICE", "NO_RESPONSE", "CUSTOMER_CANCELLED", "COMPETITOR", "OTHER")] public string? LostReason { get; set; }
    [ReadOnlyColumn, MaxLength(1000)] public string? LostRemarks { get; set; }
    [ReadOnlyColumn, MaxLength(200)] public string? CompetitorName { get; set; }
    [ReadOnlyColumn, MaxLength(30), AllowedValues(null, "CUSTOMER_WITHDREW", "NO_CAPACITY", "COMPLIANCE", "CREDIT", "DUPLICATE", "OTHER")] public string? CancelReason { get; set; }
    [ReadOnlyColumn, MaxLength(50)] public string? HandoverJobRef { get; set; }
    [ReadOnlyColumn] public DateTime? HandedOverAt { get; set; }
}
