using Trident.Crm.Business.Common;
using Trident.Crm.Business.Events;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>Approval inbox and decisions. Steps are decided in order; a rejection or return sends the version back to draft.</summary>
public sealed class ApprovalService(
    IDbSession db,
    ICurrentUserAccessor currentUser,
    IQuoteRepository quotes,
    ICrudRepository<QuoteApproval> approvals,
    ICrudRepository<QuoteVersion> versions,
    ICrudRepository<QuoteHeader> headers,
    ReferenceData refData,
    IEventPublisher events)
{
    public async Task<List<PendingApprovalRow>> InboxAsync(CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        if (!user.Can(AppFunctions.QuoteApproval, PermissionAction.Approve)) return [];
        var rows = await quotes.ListPendingApprovalsAsync(user.UserId, ct);
        if (!user.CanSeeBuyRates) rows.ForEach(r => r.MarginPct = r.MarginBase = null);
        return rows;
    }

    public async Task DecideAsync(long approvalId, ApprovalDecisionRequest req, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        if (req.Decision is not (ApprovalDecision.Approved or ApprovalDecision.Rejected or ApprovalDecision.Returned))
            throw new BusinessRuleException("Decision must be APPROVED, REJECTED or RETURNED.");
        if (req.Decision != ApprovalDecision.Approved && string.IsNullOrWhiteSpace(req.Comment))
            throw new BusinessRuleException("Say why the quote is rejected or returned.");

        await db.InTransactionAsync(async () =>
        {
            var step = await approvals.GetAsync(approvalId, ct) ?? throw new NotFoundException("Approval step not found.");
            if (step.Decision != ApprovalDecision.Pending) throw new BusinessRuleException("This step has already been decided.");
            var v = await versions.GetAsync(step.QuoteVersionId, ct) ?? throw new NotFoundException("Quote version not found.");
            if (v.VersionStatus != VersionStatus.PendingApproval) throw new BusinessRuleException("The version is no longer waiting for approval.");
            var header = await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found.");

            var all = await approvals.ListAsync(step.QuoteVersionId, ct: ct);
            if (all.Any(a => a.Decision == ApprovalDecision.Pending && a.StepNo < step.StepNo))
                throw new BusinessRuleException("An earlier approval step is still open.");
            await EnsureMayDecideAsync(user, step, v, header, ct);

            step.Decision = req.Decision;
            step.DecidedById = user.UserId;
            step.DecidedAt = DateTime.UtcNow;
            step.DecisionComment = req.Comment;
            step.RowVersion = req.RowVersion;
            await approvals.SaveAsync(step, user.UserId, ct);

            var headerId = header.QuoteHeaderId!.Value;
            if (req.Decision == ApprovalDecision.Approved)
            {
                var remaining = all.Where(a => a.QuoteApprovalId != step.QuoteApprovalId && a.Decision == ApprovalDecision.Pending).ToList();
                if (remaining.Count == 0)
                {
                    await quotes.SetVersionStatusAsync(v.QuoteVersionId!.Value, VersionStatus.Released, ApprovalStatus.Approved, null,
                        "All approvals given", user.UserId, ct);
                    await events.PublishAsync(CrmEvents.VersionReleased, "QUOTE", headerId,
                        new { header.QuoteNo, v.QuoteVersionId, v.VersionNo }, user.UserId, ct);
                }
                else
                {
                    await events.PublishAsync(CrmEvents.ApprovalRequested, "QUOTE", headerId,
                        new { header.QuoteNo, v.QuoteVersionId, v.VersionNo, next = remaining.MinBy(a => a.StepNo) }, user.UserId, ct);
                }
            }
            else
            {
                foreach (var other in all.Where(a => a.QuoteApprovalId != step.QuoteApprovalId && a.Decision == ApprovalDecision.Pending))
                {
                    other.Decision = ApprovalDecision.Cancelled;
                    await approvals.SaveAsync(other, user.UserId, ct);
                }
                var status = req.Decision == ApprovalDecision.Rejected ? ApprovalStatus.Rejected : ApprovalStatus.Returned;
                await quotes.SetVersionStatusAsync(v.QuoteVersionId!.Value, VersionStatus.Draft, status, null, req.Comment, user.UserId, ct);
            }

            await events.PublishAsync(CrmEvents.ApprovalDecided, "QUOTE", headerId,
                new { header.QuoteNo, v.QuoteVersionId, step.StepNo, req.Decision, req.Comment, decidedBy = user.LoginName }, user.UserId, ct);
        }, ct);
    }

    private async Task EnsureMayDecideAsync(CurrentUser user, QuoteApproval step, QuoteVersion v, QuoteHeader header, CancellationToken ct)
    {
        if (v.CreatedById == user.UserId || header.OwnerUserId == user.UserId)
            throw new ForbiddenException("You cannot approve your own quote.");
        user.Require(AppFunctions.QuoteApproval, PermissionAction.Approve, header.LegalEntityId);
        if (step.AssignedToId == user.UserId) return;
        if (step.AssignedToId is not null)
            throw new ForbiddenException("This step is assigned to another approver.");
        var roles = await refData.AllAsync<Role>(ct);
        var needed = roles.FirstOrDefault(r => r.RoleId == step.RequiredRoleId)?.RankNo ?? int.MaxValue;
        if (user.RankIn(header.LegalEntityId) < needed)
            throw new ForbiddenException("Your role cannot approve this step.");
    }
}
