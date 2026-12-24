using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Integration;

namespace Trident.Crm.Business.Services;

/// <summary>
/// Delivers outbox events to webhook subscribers.
///   1. Fan-out: each PENDING event gets one delivery row per matching active subscription.
///   2. Delivery: POST the event JSON, signed with HMAC-SHA256 of "{timestamp}.{body}" using the subscription secret.
///      2xx = SUCCEEDED; anything else retries with exponential backoff (1, 2, 4 … 60 min) until MAX_ATTEMPTS, then DEAD.
/// Receivers should verify X-Crm-Signature, reject timestamps older than 5 minutes and de-duplicate on X-Crm-Delivery.
/// </summary>
public sealed class WebhookDispatchService(
    IIntegrationRepository integration,
    ICrudRepository<WebhookEvent> eventsRepo,
    ICrudRepository<WebhookSubscription> subscriptions,
    ICrudRepository<WebhookDelivery> deliveries,
    IHttpClientFactory httpFactory,
    IEntityClock clock,
    ILogger<WebhookDispatchService> log)
{
    public const string HttpClientName = "webhooks";
    private const long SystemUser = 0;

    public async Task<int> FanOutAsync(CancellationToken ct = default)
    {
        var pending = await integration.ListPendingEventsAsync(200, ct);
        if (pending.Count == 0) return 0;
        var subs = await subscriptions.ListAsync(activeOnly: true, ct: ct);
        foreach (var e in pending)
        {
            var matching = subs.Where(s => Matches(s.EventFilter, e.EventType)).ToList();
            foreach (var s in matching)
                await deliveries.SaveAsync(new WebhookDelivery
                {
                    WebhookEventId = e.WebhookEventId!.Value, WebhookSubscriptionId = s.WebhookSubscriptionId!.Value,
                    DeliveryStatus = "PENDING"
                }, SystemUser, ct);
            e.EventStatus = matching.Count == 0 ? "NO_SUBSCRIBERS" : "DISPATCHED";
            e.DispatchedAt = clock.Now;
            await eventsRepo.SaveAsync(e, SystemUser, ct);
        }
        return pending.Count;
    }

    public async Task<int> DeliverDueAsync(CancellationToken ct = default)
    {
        var due = await integration.ListDueDeliveriesAsync(50, ct);
        var http = httpFactory.CreateClient(HttpClientName);
        foreach (var d in due)
        {
            var attempt = d.AttemptCount + 1;
            int? status = null;
            string? error = null;
            try
            {
                var ts = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
                using var req = new HttpRequestMessage(HttpMethod.Post, d.TargetUrl)
                {
                    Content = new StringContent(d.PayloadJson, Encoding.UTF8, "application/json")
                };
                req.Headers.Add("X-Crm-Event", d.EventType);
                req.Headers.Add("X-Crm-Delivery", d.WebhookDeliveryId.ToString());
                req.Headers.Add("X-Crm-Timestamp", ts);
                req.Headers.Add("X-Crm-Signature", "sha256=" + Sign(d.SecretKey, ts, d.PayloadJson));
                req.Headers.UserAgent.Add(new ProductInfoHeaderValue("Crm-Webhooks", "1.0"));
                using var res = await http.SendAsync(req, ct);
                status = (int)res.StatusCode;
                if (!res.IsSuccessStatusCode) error = $"HTTP {status}";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                error = ex.Message;
            }

            var ok = error is null;
            await deliveries.SaveAsync(new WebhookDelivery
            {
                WebhookDeliveryId = d.WebhookDeliveryId, RowVersion = d.RowVersion,
                WebhookEventId = d.WebhookEventId, WebhookSubscriptionId = d.WebhookSubscriptionId,
                AttemptCount = attempt,
                DeliveryStatus = ok ? "SUCCEEDED" : attempt >= d.MaxAttempts ? "DEAD" : "FAILED",
                NextAttemptAt = ok ? null : clock.Now.AddMinutes(Math.Min(60, Math.Pow(2, attempt - 1))),
                LastHttpStatus = status,
                LastError = error is null ? null : error[..Math.Min(error.Length, 2000)],
                DeliveredAt = ok ? clock.Now : null
            }, SystemUser, ct);
            if (!ok) log.LogWarning("Webhook delivery {Id} to {Url} failed (attempt {Attempt}): {Error}", d.WebhookDeliveryId, d.TargetUrl, attempt, error);
        }
        return due.Count;
    }

    /// <summary>"*" matches all; otherwise a comma list of names or prefixes ending in ".*", e.g. "quote.accepted, rate.*".</summary>
    public static bool Matches(string filter, string eventType) =>
        filter.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Any(f =>
            f == "*" || string.Equals(f, eventType, StringComparison.OrdinalIgnoreCase)
            || (f.EndsWith(".*") && eventType.StartsWith(f[..^1], StringComparison.OrdinalIgnoreCase)));

    public static string Sign(string secret, string timestamp, string body)
    {
        var mac = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
        return Convert.ToHexStringLower(mac);
    }
}
