using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trident.Crm.Api.Infrastructure;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Api.Controllers;

/// <summary>One quote version: read it whole, edit its parts while it is a draft, and move it through the lifecycle.</summary>
[ApiController]
[Authorize]
[Route("api/quote-versions/{versionId:long}")]
public sealed class QuoteVersionsController(QuoteService quotes, QuoteEditService edit, IOptions<JsonOptions> json) : ControllerBase
{
    [HttpGet]
    public Task<QuoteVersionBundle> Get(long versionId, CancellationToken ct) => quotes.GetVersionAsync(versionId, ct);

    /// <summary>Update version fields (incoterm, currency, validity, parties, remarks). Draft only.</summary>
    [HttpPut]
    public Task<QuoteVersion> Update(long versionId, QuoteVersion version, CancellationToken ct)
    {
        version.QuoteVersionId = versionId;
        return edit.SaveVersionAsync(version, ct);
    }

    /// <summary>
    /// Save a part of the version. {part} is one of: options, cargo, legs, air, ocean, road, rail, customs,
    /// customs-lines, courier, equipment, charges, terms. No id = insert; id + rowVersion = update.
    /// </summary>
    [HttpPost("{part}")]
    public async Task<IActionResult> SavePart(long versionId, string part, [FromBody] JsonElement body, CancellationToken ct)
    {
        var type = PartType(part);
        var entity = GenericDispatch.Deserialize(body, type, json.Value.JsonSerializerOptions);
        return Ok(await GenericDispatch.InvokeAsync(edit, nameof(QuoteEditService.SaveAsync), type, versionId, entity, ct));
    }

    [HttpDelete("{part}/{id:long}")]
    public async Task<IActionResult> DeletePart(long versionId, string part, long id, [FromQuery] int rowVersion, CancellationToken ct)
    {
        await GenericDispatch.InvokeAsync(edit, nameof(QuoteEditService.DeleteAsync), PartType(part), versionId, id, rowVersion, ct);
        return NoContent();
    }

    /// <summary>Recalculate chargeable weight, VAT codes, amounts, margin and totals.</summary>
    [HttpPost("recalculate")]
    public Task<QuoteVersionBundle> Recalculate(long versionId, CancellationToken ct) => quotes.RecalculateAsync(versionId, ct);

    /// <summary>Take a fresh FX snapshot from today's rates and recalculate (draft only).</summary>
    [HttpPost("refresh-fx")]
    public Task<QuoteVersionBundle> RefreshFx(long versionId, CancellationToken ct) => quotes.RefreshFxAsync(versionId, ct);

    /// <summary>Submit for approval. Returns RELEASED when no approval is needed, else PENDING_APPROVAL with the reasons.</summary>
    [HttpPost("submit")]
    public Task<SubmitResult> Submit(long versionId, CancellationToken ct) => quotes.SubmitAsync(versionId, ct);

    /// <summary>Pull a pending or released version back to draft.</summary>
    [HttpPost("reopen")]
    public async Task<IActionResult> Reopen(long versionId, CancellationToken ct)
    {
        await quotes.ReopenAsync(versionId, ct);
        return NoContent();
    }

    /// <summary>Mark as sent to the customer. The version is frozen from here on.</summary>
    [HttpPost("send")]
    public async Task<IActionResult> Send(long versionId, SendRequest req, CancellationToken ct)
    {
        await quotes.SendAsync(versionId, req, ct);
        return NoContent();
    }

    /// <summary>Record the customer's answer: ACCEPTED (locks the rates), DECLINED or COUNTERED.</summary>
    [HttpPost("respond")]
    public async Task<IActionResult> Respond(long versionId, CustomerResponseRequest req, CancellationToken ct)
    {
        await quotes.RespondAsync(versionId, req, ct);
        return NoContent();
    }

    /// <summary>Copy this version (sent, countered, expired, superseded or withdrawn) into a new draft. Returns the new version id.</summary>
    [HttpPost("revise")]
    public async Task<ActionResult<long>> Revise(long versionId, ReviseRequest req, CancellationToken ct) =>
        Ok(await quotes.ReviseAsync(versionId, req, ct));

    /// <summary>Take back an offer that is with the customer. Returns the id of the draft to continue with.</summary>
    [HttpPost("withdraw")]
    public async Task<ActionResult<long>> Withdraw(long versionId, ReasonRequest req, CancellationToken ct) =>
        Ok(await quotes.WithdrawOfferAsync(versionId, req, ct));

    /// <summary>Drop a revision that was never sent. Returns the id of the version the quote falls back to.</summary>
    [HttpPost("discard")]
    public async Task<ActionResult<long>> Discard(long versionId, CancellationToken ct) => Ok(await quotes.DiscardAsync(versionId, ct));

    private static Type PartType(string part) =>
        QuoteEditService.Parts.TryGetValue(part, out var t) ? t : throw new NotFoundException($"Unknown quote part '{part}'.");
}
