using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/delegations")]
public sealed class DelegationsController(DelegationService delegations) : ControllerBase
{
    /// <summary>Active delegations the signed-in user gave or received; all of them for an administrator.</summary>
    [HttpGet]
    public Task<List<ApprovalDelegation>> List(CancellationToken ct) => delegations.ListAsync(ct);

    /// <summary>What can be delegated, and to whom. An administrator may ask for another user.</summary>
    [HttpGet("options")]
    public Task<List<DelegationOption>> Options([FromQuery] long? fromUserId, CancellationToken ct) => delegations.OptionsAsync(fromUserId, ct);

    [HttpPost]
    public Task<ApprovalDelegation> Create(CreateDelegationRequest req, CancellationToken ct) => delegations.CreateAsync(req, ct);

    [HttpPost("{id:long}/end")]
    public async Task<IActionResult> End(long id, EndDelegationRequest req, CancellationToken ct)
    {
        await delegations.EndAsync(id, req.RowVersion, ct);
        return NoContent();
    }
}
