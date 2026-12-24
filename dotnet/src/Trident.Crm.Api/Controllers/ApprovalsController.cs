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
    /// <summary>Steps waiting for the signed-in user (their department, their role, or delegated to them).</summary>
    [HttpGet("inbox")]
    public Task<List<PendingApprovalRow>> Inbox(CancellationToken ct) => approvals.InboxAsync(ct);

    /// <summary>Steps still with people below the signed-in user, who may decide them directly.</summary>
    [HttpGet("direct")]
    public Task<List<DirectApprovalRow>> Direct(CancellationToken ct) => approvals.DirectAsync(ct);

    /// <summary>APPROVED, RETURNED, REJECTED or FORWARDED (to the GM) in place of the people below; approving needs reviewed = true.</summary>
    [HttpPost("direct")]
    public async Task<IActionResult> DecideDirectly(DirectDecisionRequest req, CancellationToken ct)
    {
        await approvals.DecideDirectlyAsync(req, ct);
        return NoContent();
    }

    /// <summary>APPROVED, RETURNED, REJECTED or FORWARDED (the last step of a department, to the GM).</summary>
    [HttpPost("{approvalId:long}/decision")]
    public async Task<IActionResult> Decide(long approvalId, ApprovalDecisionRequest req, CancellationToken ct)
    {
        await approvals.DecideAsync(approvalId, req, ct);
        return NoContent();
    }

    /// <summary>People the signed-in user may hand this step to.</summary>
    [HttpGet("{approvalId:long}/delegates")]
    public Task<List<DelegateCandidate>> Delegates(long approvalId, CancellationToken ct) => approvals.DelegatesAsync(approvalId, ct);

    /// <summary>Hands one step to somebody else. For a period, use /api/delegations.</summary>
    [HttpPost("{approvalId:long}/delegate")]
    public async Task<IActionResult> Delegate(long approvalId, DelegateStepRequest req, CancellationToken ct)
    {
        await approvals.DelegateAsync(approvalId, req, ct);
        return NoContent();
    }
}
