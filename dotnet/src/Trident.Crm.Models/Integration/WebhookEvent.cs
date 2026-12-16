// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Integration;

[CrmTable("CRM_WEBHOOK_EVENT", "CRM_INTEGRATION_PKG", "WEBHOOK_EVENT")]
public partial class WebhookEvent : AuditedEntity
{
    [CrmKey] public long? WebhookEventId { get; set; }
    [Required, MaxLength(100)] public string EventType { get; set; } = "";
    [Required, MaxLength(50)] public string AggregateType { get; set; } = "";
    public long AggregateId { get; set; }
    [Clob] public string PayloadJson { get; set; }
    public DateTime OccurredAt { get; set; }
    [Required, MaxLength(20), AllowedValues("PENDING", "DISPATCHED", "NO_SUBSCRIBERS")] public string EventStatus { get; set; } = "PENDING";
    public DateTime? DispatchedAt { get; set; }
}
