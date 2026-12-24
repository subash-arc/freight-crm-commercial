using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Api.Controllers;

/// <summary>Quotation templates. To start a quote from one, POST /api/quotes with quoteTemplateId.</summary>
[ApiController]
[Authorize]
[Route("api/quote-templates")]
public sealed class QuoteTemplatesController(QuoteTemplateService templates) : ControllerBase
{
    /// <summary>Standard templates of the user's entities plus the user's own (those who maintain standard templates see everyone's).</summary>
    [HttpGet]
    public Task<List<QuoteTemplate>> List([FromQuery] bool includeInactive = false, CancellationToken ct = default) =>
        templates.ListAsync(includeInactive, ct);

    [HttpGet("{id:long}")]
    public Task<TemplateBundle> Get(long id, CancellationToken ct) => templates.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<TemplateBundle>> Create(TemplateBundle bundle, CancellationToken ct) =>
        Created(await templates.SaveAsync(null, bundle, ct));

    /// <summary>Replace the whole template. Send back template.rowVersion; a stale one is refused with 409.</summary>
    [HttpPut("{id:long}")]
    public Task<TemplateBundle> Update(long id, TemplateBundle bundle, CancellationToken ct) => templates.SaveAsync(id, bundle, ct);

    /// <summary>Save a quote version as a template.</summary>
    [HttpPost("from-version/{versionId:long}")]
    public async Task<ActionResult<TemplateBundle>> FromVersion(long versionId, TemplateFromVersionRequest req, CancellationToken ct) =>
        Created(await templates.CreateFromVersionAsync(versionId, req, ct));

    /// <summary>Copy a template into the user's own templates to customise it.</summary>
    [HttpPost("{id:long}/copy")]
    public async Task<ActionResult<TemplateBundle>> Copy(long id, TemplateCopyRequest req, CancellationToken ct) =>
        Created(await templates.CopyAsync(id, req, ct));

    /// <summary>Archive or restore.</summary>
    [HttpPost("{id:long}/active")]
    public async Task<IActionResult> SetActive(long id, TemplateActiveRequest req, CancellationToken ct)
    {
        await templates.SetActiveAsync(id, req, ct);
        return NoContent();
    }

    private CreatedAtActionResult Created(TemplateBundle b) => CreatedAtAction(nameof(Get), new { id = b.Template.QuoteTemplateId }, b);
}
