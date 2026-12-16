// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Integration;

[CrmTable("CRM_INBOUND_MESSAGE", "CRM_INTEGRATION_PKG", "INBOUND_MESSAGE")]
public partial class InboundMessage : AuditedEntity
{
    [CrmKey] public long? InboundMessageId { get; set; }
    [Required, MaxLength(50)] public string SourceSystem { get; set; } = "";
    [Required, MaxLength(50)] public string MessageType { get; set; } = "";
    [MaxLength(200)] public string? ExternalRef { get; set; }
    [Clob] public string PayloadJson { get; set; }
    public DateTime ReceivedAt { get; set; }
    [Required, MaxLength(20), AllowedValues("RECEIVED", "PROCESSED", "FAILED", "IGNORED")] public string ProcessStatus { get; set; } = "RECEIVED";
    [MaxLength(2000)] public string? ErrorText { get; set; }
}
