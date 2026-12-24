using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Api.Auth;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Events;
using Trident.Crm.Business.Services;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Integration;

namespace Trident.Crm.Api.Controllers;

/// <summary>Settings for one inbound webhook source (appsettings "Webhooks:Inbound:{source}").</summary>
public sealed class InboundSourceOptions
{
    public string Secret { get; set; } = "";
    /// <summary>CRM login the work runs as (needs a CRM_APP_USER row), e.g. "integration".</summary>
    public string RunAs { get; set; } = "integration";
    public long LegalEntityId { get; set; }
    /// <summary>RATE_IMPORT_BATCH source type for rate sheets: CARRIER_PORTAL, EMAIL or API.</summary>
    public string RateSourceType { get; set; } = "API";
}

/// <summary>
/// Inbound webhooks (carrier portals, email parsers, the future CRM) and outbound delivery admin.
/// Inbound requests are signed like outbound ones: X-Crm-Timestamp and X-Crm-Signature = sha256=HMAC(secret, "{ts}.{body}").
/// </summary>
[ApiController]
[Route("api/webhooks")]
public sealed class WebhooksController(
    IConfiguration config,
    IServiceProvider sp,
    ICrudRepository<InboundMessage> inbound,
    ICrudRepository<WebhookDelivery> deliveries,
    ICurrentUserAccessor currentUser,
    IEntityClock clock) : ControllerBase
{
    private static readonly TimeSpan MaxSkew = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Receive a message. Header X-Crm-Message-Type selects the handler ("rate-sheet" creates a rate batch for review);
    /// X-Crm-Message-Id makes retries idempotent. Other types are stored for later processing.
    /// </summary>
    [HttpPost("inbound/{source}")]
    [AllowAnonymous]
    public async Task<IActionResult> Receive(string source, CancellationToken ct)
    {
        var opts = config.GetSection($"Webhooks:Inbound:{source}").Get<InboundSourceOptions>();
        if (opts is null || string.IsNullOrEmpty(opts.Secret)) return NotFound();

        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync(ct);
        var ts = Request.Headers["X-Crm-Timestamp"].FirstOrDefault();
        var sig = Request.Headers["X-Crm-Signature"].FirstOrDefault();
        if (!long.TryParse(ts, out var unix) || DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeSeconds(unix) > MaxSkew)
            return Unauthorized("Missing or stale timestamp.");
        var expected = "sha256=" + WebhookDispatchService.Sign(opts.Secret, ts!, body);
        if (sig is null || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(sig)))
            return Unauthorized("Bad signature.");

        // the rest of the request runs as the configured integration user
        HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, opts.RunAs), new Claim(CurrentUserAccessor.EntityClaim, opts.LegalEntityId.ToString())], "Webhook"));
        var user = await currentUser.GetAsync(ct);
        var type = Request.Headers["X-Crm-Message-Type"].FirstOrDefault() ?? "unknown";
        var messageId = Request.Headers["X-Crm-Message-Id"].FirstOrDefault();

        InboundMessage msg;
        try
        {
            msg = await inbound.SaveAsync(new InboundMessage
            {
                SourceSystem = source, MessageType = type, ExternalRef = messageId, PayloadJson = body, ReceivedAt = clock.Now
            }, user.UserId, ct);
        }
        catch (CrmDataException ex) when (ex.Kind == CrmDataErrorKind.Duplicate)
        {
            return Ok(new { duplicate = true });
        }

        try
        {
            object? result = null;
            if (type == "rate-sheet")
            {
                var sheet = JsonSerializer.Deserialize<InboundRateSheet>(body, OutboxEventPublisher.Json)
                            ?? throw new BusinessRuleException("Empty rate sheet.");
                var batch = await sp.GetRequiredService<RateService>().ReceiveSheetAsync(opts.LegalEntityId, opts.RateSourceType, sheet, ct);
                result = new { batch.RateImportBatchId, batch.BatchNo, batch.TotalRowCount, batch.ErrorRowCount };
                msg.ProcessStatus = "PROCESSED";
            }
            await inbound.SaveAsync(msg, user.UserId, ct);
            return Accepted(new { msg.InboundMessageId, msg.ProcessStatus, result });
        }
        catch (Exception ex) when (ex is BusinessRuleException or CrmDataException or JsonException)
        {
            msg.ProcessStatus = "FAILED";
            msg.ErrorText = ex.Message.Length > 2000 ? ex.Message[..2000] : ex.Message;
            await inbound.SaveAsync(msg, user.UserId, ct);
            return UnprocessableEntity(new { msg.InboundMessageId, error = ex.Message });
        }
    }

    /// <summary>Retry a failed or dead delivery now (administrators).</summary>
    [HttpPost("deliveries/{id:long}/retry")]
    [Authorize]
    public async Task<IActionResult> Retry(long id, CancellationToken ct)
    {
        var user = await currentUser.GetAsync(ct);
        if (!user.IsAdmin) throw new ForbiddenException("Administrators only.");
        var d = await deliveries.GetAsync(id, ct) ?? throw new NotFoundException("Delivery not found.");
        d.DeliveryStatus = "PENDING";
        d.NextAttemptAt = null;
        await deliveries.SaveAsync(d, user.UserId, ct);
        return NoContent();
    }
}
