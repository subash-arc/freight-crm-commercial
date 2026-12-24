using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Api.Controllers;

/// <summary>Quote headers: search, create, edit and close.</summary>
[ApiController]
[Authorize]
[Route("api/quotes")]
public sealed class QuotesController(QuoteService quotes) : ControllerBase
{
    [HttpGet]
    public Task<List<QuoteSearchRow>> Search([FromQuery] QuoteSearchFilter filter, CancellationToken ct) => quotes.SearchAsync(filter, ct);

    /// <summary>Create a quote with version 1, option A, one leg per requested service and the default terms.</summary>
    [HttpPost]
    public async Task<ActionResult<QuoteDetail>> Create(CreateQuoteRequest req, CancellationToken ct)
    {
        var detail = await quotes.CreateAsync(req, ct);
        return CreatedAtAction(nameof(Get), new { id = detail.Header.QuoteHeaderId }, detail);
    }

    [HttpGet("{id:long}")]
    public Task<QuoteDetail> Get(long id, CancellationToken ct) => quotes.GetDetailAsync(id, ct);

    [HttpPut("{id:long}")]
    public Task<QuoteHeader> Update(long id, QuoteHeader header, CancellationToken ct)
    {
        header.QuoteHeaderId = id;
        return quotes.SaveHeaderAsync(header, ct);
    }

    [HttpPost("{id:long}/lost")]
    public async Task<IActionResult> MarkLost(long id, MarkLostRequest req, CancellationToken ct)
    {
        await quotes.MarkLostAsync(id, req, ct);
        return NoContent();
    }

    [HttpPost("{id:long}/cancel")]
    public async Task<IActionResult> Cancel(long id, CancelRequest req, CancellationToken ct)
    {
        await quotes.CancelAsync(id, req, ct);
        return NoContent();
    }

    /// <summary>Reopen a lost or cancelled quote with a new draft of its last version. Returns the new version id.</summary>
    [HttpPost("{id:long}/reopen")]
    public async Task<ActionResult<long>> Reopen(long id, ReasonRequest req, CancellationToken ct) => Ok(await quotes.ReopenQuoteAsync(id, req, ct));

    /// <summary>Hand a won quote to Operations; publishes quote.handover.requested with the accepted version.</summary>
    [HttpPost("{id:long}/handover")]
    public async Task<IActionResult> Handover(long id, HandoverRequest req, CancellationToken ct)
    {
        await quotes.HandoverAsync(id, req, ct);
        return NoContent();
    }
}
