using Trident.Crm.DataAccess.Core;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Integration;

namespace Trident.Crm.DataAccess.Repositories;

public interface IIntegrationRepository
{
    Task<List<WebhookEvent>> ListPendingEventsAsync(int limit, CancellationToken ct = default);
    Task<List<DueDeliveryRow>> ListDueDeliveriesAsync(int limit, CancellationToken ct = default);
}

public sealed class IntegrationRepository(IDbSession session) : RepositoryBase(session), IIntegrationRepository
{
    public Task<List<WebhookEvent>> ListPendingEventsAsync(int limit, CancellationToken ct = default) =>
        QueryAsync<WebhookEvent>("CRM_INTEGRATION_PKG.LIST_PENDING_EVENTS", c => c.In("p_limit", limit), ct);

    public Task<List<DueDeliveryRow>> ListDueDeliveriesAsync(int limit, CancellationToken ct = default) =>
        QueryAsync<DueDeliveryRow>("CRM_INTEGRATION_PKG.LIST_DUE_DELIVERIES", c => c.In("p_limit", limit), ct);
}
