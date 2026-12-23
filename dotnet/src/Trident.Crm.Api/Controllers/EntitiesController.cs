using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Trident.Crm.Api.Infrastructure;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Api.Controllers;

/// <summary>
/// Generic CRUD for master data, parties, users, contracts and integration settings, e.g.
/// GET /api/entities/charge-code, POST /api/entities/party, GET /api/entities/contact?parentId=12.
/// </summary>
[ApiController]
[Authorize]
[Route("api/entities")]
public sealed class EntitiesController(EntityService service, IOptions<JsonOptions> json) : ControllerBase
{
    /// <summary>The list of entity routes with their table, parent and the permission function that covers changes (none = administrators only).</summary>
    [HttpGet]
    public IActionResult Catalogue() => Ok(EntityRegistry.All.Values.Select(r => new
    {
        r.Route,
        EntityRegistry.Table(r).Table,
        EntityRegistry.Table(r).Parent,
        ReadOnly = EntityRegistry.IsReadOnly(r),
        r.Function
    }).OrderBy(x => x.Route));

    [HttpGet("{route}")]
    public async Task<IActionResult> List(string route, [FromQuery] long? parentId, [FromQuery] bool activeOnly = true, CancellationToken ct = default)
    {
        var reg = Resolve(route, write: false);
        return Ok(await GenericDispatch.InvokeAsync(service, nameof(EntityService.ListAsync), reg.Type, reg, parentId, activeOnly, ct));
    }

    [HttpGet("{route}/{id:long}")]
    public async Task<IActionResult> Get(string route, long id, CancellationToken ct)
    {
        var reg = Resolve(route, write: false);
        var row = await GenericDispatch.InvokeAsync(service, nameof(EntityService.GetAsync), reg.Type, reg, id, ct);
        return row is null ? NotFound() : Ok(row);
    }

    /// <summary>Insert (no id) or update (id + rowVersion). Returns the saved row with its new id and rowVersion.</summary>
    [HttpPost("{route}")]
    public async Task<IActionResult> Save(string route, [FromBody] JsonElement body, CancellationToken ct)
    {
        var reg = Resolve(route, write: true);
        var entity = GenericDispatch.Deserialize(body, reg.Type, json.Value.JsonSerializerOptions);
        return Ok(await GenericDispatch.InvokeAsync(service, nameof(EntityService.SaveAsync), reg.Type, reg, entity, ct));
    }

    [HttpDelete("{route}/{id:long}")]
    public async Task<IActionResult> Delete(string route, long id, [FromQuery] int rowVersion, CancellationToken ct)
    {
        var reg = Resolve(route, write: true);
        await GenericDispatch.InvokeAsync(service, nameof(EntityService.DeleteAsync), reg.Type, reg, id, rowVersion, ct);
        return NoContent();
    }

    private static EntityRegistration Resolve(string route, bool write)
    {
        if (!EntityRegistry.All.TryGetValue(route, out var reg)) throw new NotFoundException($"Unknown entity '{route}'.");
        if (write && EntityRegistry.IsReadOnly(reg)) throw new ForbiddenException($"'{route}' is read-only here.");
        return reg;
    }
}
