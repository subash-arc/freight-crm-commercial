using Trident.Crm.Business.Services;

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

/// <summary>Once a night (and at start-up): expire quotes past validity, flag contracts entering their notice period.</summary>
public sealed class NightlyJob(IServiceScopeFactory scopes, ILogger<NightlyJob> log) : BackgroundService
{
    private const long SystemUser = 0;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var expired = await scope.ServiceProvider.GetRequiredService<QuoteService>().ExpireDueAsync(SystemUser, stoppingToken);
                var expiring = await scope.ServiceProvider.GetRequiredService<RateService>().FlagExpiringContractsAsync(SystemUser, stoppingToken);
                log.LogInformation("Nightly job: {Expired} quote versions expired, {Expiring} contracts flagged expiring", expired, expiring);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "Nightly job failed");
            }
            var next = DateTime.Today.AddDays(1).AddHours(1); // 01:00 server time
            await Task.Delay(next - DateTime.Now, stoppingToken);
        }
    }
}
