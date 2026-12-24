using Trident.Crm.Business.Services;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.MasterData;

namespace Trident.Crm.Api.Background;

/// <summary>Moves outbox events to subscribers every few seconds.</summary>
public sealed class WebhookDispatcherJob(IServiceScopeFactory scopes, IConfiguration config, ILogger<WebhookDispatcherJob> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(config.GetValue("Webhooks:DispatchIntervalSeconds", 10));
        using var timer = new PeriodicTimer(interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var svc = scope.ServiceProvider.GetRequiredService<WebhookDispatchService>();
                await svc.FanOutAsync(stoppingToken);
                await svc.DeliverDueAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Webhook dispatch failed");
            }
        }
    }
}

/// <summary>
/// At start-up and just after every hour, per legal entity in its own time: expire quotes past validity, flag contracts entering
/// their notice period. Hourly, so that each entity's day closes soon after its own midnight; the other runs find nothing to do.
/// </summary>
public sealed class DailyJob(IServiceScopeFactory scopes, ILogger<DailyJob> log) : BackgroundService
{
    private const long SystemUser = 0;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                foreach (var entity in await EntitiesAsync(stoppingToken)) await RunAsync(entity, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Daily job failed");
            }
            await Task.Delay(TimeSpan.FromMinutes(61 - DateTime.UtcNow.Minute), stoppingToken);
        }
    }

    private async Task<List<LegalEntity>> EntitiesAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICrudRepository<LegalEntity>>().ListAsync(activeOnly: false, ct: ct);
    }

    private async Task RunAsync(LegalEntity entity, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IEntityClock>().UseAsync(entity.TimeZone, ct);
            var id = entity.LegalEntityId!.Value;
            var expired = await scope.ServiceProvider.GetRequiredService<QuoteService>().ExpireDueAsync(id, SystemUser, ct);
            var expiring = await scope.ServiceProvider.GetRequiredService<RateService>().FlagExpiringContractsAsync(id, SystemUser, ct);
            if (expired + expiring > 0)
                log.LogInformation("Daily job {Entity}: {Expired} quote versions expired, {Expiring} contracts flagged expiring", entity.EntityCode, expired, expiring);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Daily job failed for {Entity}", entity.EntityCode); // the other entities still run
        }
    }
}
