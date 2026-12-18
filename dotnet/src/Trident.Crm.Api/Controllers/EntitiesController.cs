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
public sealed class EntitiesController(EntityService service, ICurrentUserAccessor currentUser, IOptions<JsonOptions> json) : ControllerBase
{
    /// <summary>The list of entity routes with their table, parent and write access (drives the React master-data screens).</summary>
    [HttpGet]
    public IActionResult Catalogue() => Ok(EntityRegistry.All.Values.Select(r => new
    {
        r.Route,
        EntityRegistry.Table(r).Table,
        EntityRegistry.Table(r).Parent,
        WriteAccess = EntityRegistry.IsReadOnly(r) ? "None" : r.WriteAccess.ToString()
    }).OrderBy(x => x.Route));

    [HttpGet("{route}")]
    public async Task<IActionResult> List(string route, [FromQuery] long? parentId, [FromQuery] bool activeOnly = true, CancellationToken ct = default)
    {
        var reg = await ResolveAsync(route, write: false, ct);
        return Ok(await GenericDispatch.InvokeAsync(service, nameof(EntityService.ListAsync), reg.Type, parentId, activeOnly, ct));
    }

    [HttpGet("{route}/{id:long}")]
    public async Task<IActionResult> Get(string route, long id, CancellationToken ct)
    {
        var reg = await ResolveAsync(route, write: false, ct);
        var row = await GenericDispatch.InvokeAsync(service, nameof(EntityService.GetAsync), reg.Type, id, ct);
        return row is null ? NotFound() : Ok(row);
    }

    /// <summary>Insert (no id) or update (id + rowVersion). Returns the saved row with its new id and rowVersion.</summary>
    [HttpPost("{route}")]
    public async Task<IActionResult> Save(string route, [FromBody] JsonElement body, CancellationToken ct)
    {
        var reg = await ResolveAsync(route, write: true, ct);
        var entity = GenericDispatch.Deserialize(body, reg.Type, json.Value.JsonSerializerOptions);
        return Ok(await GenericDispatch.InvokeAsync(service, nameof(EntityService.SaveAsync), reg.Type, entity, reg.WriteAccess, ct));
    }

    [HttpDelete("{route}/{id:long}")]
    public async Task<IActionResult> Delete(string route, long id, [FromQuery] int rowVersion, CancellationToken ct)
    {
        var reg = await ResolveAsync(route, write: true, ct);
        await GenericDispatch.InvokeAsync(service, nameof(EntityService.DeleteAsync), reg.Type, id, rowVersion, reg.WriteAccess, ct);
        return NoContent();
    }

    private async Task<EntityRegistration> ResolveAsync(string route, bool write, CancellationToken ct)
    {
        if (!EntityRegistry.All.TryGetValue(route, out var reg)) throw new NotFoundException($"Unknown entity '{route}'.");
        if (write && EntityRegistry.IsReadOnly(reg)) throw new ForbiddenException($"'{route}' is read-only here.");
        if (EntityRegistry.AdminRead.Contains(EntityRegistry.Table(reg).Name) && !(await currentUser.GetAsync(ct)).IsAdmin)
            throw new ForbiddenException("Administrators only.");
        return reg;
    }
}
