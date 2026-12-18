// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Rates;

[CrmTable("CRM_VENDOR_RFQ", "CRM_RATE_PKG", "VENDOR_RFQ", Parent = "QUOTE_LEG_ID")]
public partial class VendorRfq : AuditedEntity
{
    [CrmKey] public long? VendorRfqId { get; set; }
    [Required, MaxLength(30)] public string RfqNo { get; set; } = "";
    public long QuoteLegId { get; set; }
    public long VendorId { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? ReplyDueAt { get; set; }
    [MaxLength(300)] public string? EmailThreadRef { get; set; }
    [Required, MaxLength(20), AllowedValues("DRAFT", "SENT", "REPLIED", "SELECTED", "DECLINED", "EXPIRED")] public string RfqStatus { get; set; } = "DRAFT";
    [MaxLength(1000)] public string? Remarks { get; set; }
}
