using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Api.Controllers;

/// <summary>What each role may do, per function (administrators only).</summary>
[ApiController]
[Authorize]
[Route("api/permissions")]
public sealed class PermissionsController(PermissionService permissions) : ControllerBase
{
    [HttpGet]
    public Task<PermissionTable> Get(CancellationToken ct) => permissions.GetAsync(ct);

    /// <summary>Save the changed cells in one go; returns the whole table.</summary>
    [HttpPut]
    public Task<PermissionTable> Save(List<RolePermission> changed, CancellationToken ct) => permissions.SaveAsync(changed, ct);
}
