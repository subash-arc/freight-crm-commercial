using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Dtos;

namespace Trident.Crm.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/approvals")]
public sealed class ApprovalsController(ApprovalService approvals) : ControllerBase
{
    /// <summary>Steps waiting for the signed-in user (assigned to them, or open to their role).</summary>
    [HttpGet("inbox")]
    public Task<List<PendingApprovalRow>> Inbox(CancellationToken ct) => approvals.InboxAsync(ct);

    [HttpPost("{approvalId:long}/decision")]
    public async Task<IActionResult> Decide(long approvalId, ApprovalDecisionRequest req, CancellationToken ct)
    {
        await approvals.DecideAsync(approvalId, req, ct);
        return NoContent();
    }
}
