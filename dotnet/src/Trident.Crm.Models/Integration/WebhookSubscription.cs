// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Integration;

[CrmTable("CRM_WEBHOOK_SUBSCRIPTION", "CRM_INTEGRATION_PKG", "WEBHOOK_SUBSCRIPTION", HasActiveFilter = true)]
public partial class WebhookSubscription : AuditedEntity
{
    [CrmKey] public long? WebhookSubscriptionId { get; set; }
    [Required, MaxLength(100)] public string SubscriberName { get; set; } = "";
    [Required, MaxLength(1000)] public string TargetUrl { get; set; } = "";
    [Required, MaxLength(1000)] public string EventFilter { get; set; } = "*";
    [Required, MaxLength(200)] public string SecretKey { get; set; } = "";
    public int MaxAttempts { get; set; }
    public bool IsActive { get; set; } = true;
}
