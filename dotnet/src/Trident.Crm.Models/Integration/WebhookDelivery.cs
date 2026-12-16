// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Integration;

[CrmTable("CRM_WEBHOOK_DELIVERY", "CRM_INTEGRATION_PKG", "WEBHOOK_DELIVERY", Parent = "WEBHOOK_EVENT_ID")]
public partial class WebhookDelivery : AuditedEntity
{
    [CrmKey] public long? WebhookDeliveryId { get; set; }
    public long WebhookEventId { get; set; }
    public long WebhookSubscriptionId { get; set; }
    public int AttemptCount { get; set; }
    [Required, MaxLength(20), AllowedValues("PENDING", "SUCCEEDED", "FAILED", "DEAD")] public string DeliveryStatus { get; set; } = "PENDING";
    public DateTime? NextAttemptAt { get; set; }
    public int? LastHttpStatus { get; set; }
    [MaxLength(2000)] public string? LastError { get; set; }
    public DateTime? DeliveredAt { get; set; }
}
