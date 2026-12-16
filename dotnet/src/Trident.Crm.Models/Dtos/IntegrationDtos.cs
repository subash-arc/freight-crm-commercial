namespace Trident.Crm.Models.Dtos;

public sealed class DueDeliveryRow
{
    public long WebhookDeliveryId { get; set; }
    public long WebhookEventId { get; set; }
    public long WebhookSubscriptionId { get; set; }
    public int AttemptCount { get; set; }
    public int RowVersion { get; set; }
    public string TargetUrl { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public int MaxAttempts { get; set; }
    public string EventType { get; set; } = "";
    public string PayloadJson { get; set; } = "";
    public DateTime OccurredAt { get; set; }
}
