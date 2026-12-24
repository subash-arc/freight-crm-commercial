using System.Text.Json;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Integration;

namespace Trident.Crm.Business.Events;

/// <summary>
/// Writes domain events to the CRM_WEBHOOK_EVENT outbox in the caller's transaction. The webhook dispatcher
/// delivers them to subscribers afterwards, so an event is never sent for a change that rolled back.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(string eventType, string aggregateType, long aggregateId, object payload, long userId, CancellationToken ct = default);
}

public sealed class OutboxEventPublisher(ICrudRepository<WebhookEvent> events, IEntityClock clock) : IEventPublisher
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task PublishAsync(string eventType, string aggregateType, long aggregateId, object payload, long userId, CancellationToken ct = default) =>
        events.SaveAsync(new WebhookEvent
        {
            EventType = eventType,
            AggregateType = aggregateType,
            AggregateId = aggregateId,
            OccurredAt = clock.Now,
            PayloadJson = JsonSerializer.Serialize(new
            {
                @event = eventType,
                aggregateType,
                aggregateId,
                occurredAt = clock.NowWithOffset,
                data = payload
            }, Json)
        }, userId, ct);
}
