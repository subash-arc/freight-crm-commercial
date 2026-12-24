using Trident.Crm.Business.Approval;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Events;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>
/// Approval inbox, decisions and handing a step to somebody else. Who may decide is worked out by <see cref="ApproverDirectory"/>.
/// Departments decide side by side, each in its own order (see <see cref="ApproverDirectory.IsOpen"/>); a rejection or return sends the version back to draft.
/// </summary>
public sealed class ApprovalService(
    IDbSession db,
    ICurrentUserAccessor currentUser,
    IQuoteRepository quotes,
    ICrudRepository<QuoteApproval> approvals,
    ICrudRepository<QuoteVersion> versions,
    ICrudRepository<QuoteHeader> headers,
    ApproverDirectoryLoader approverDirectory,
    IApprovalRepository approvalData,
    IEventPublisher events,
    IEntityClock clock)
{
    public async Task<List<PendingApprovalRow>> InboxAsync(CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        if (!user.Can(AppFunctions.QuoteApproval, PermissionAction.Approve)) return [];
        var directory = await approverDirectory.LoadAsync(ct);
        var rows = new List<PendingApprovalRow>();
        foreach (var quote in (await quotes.ListPendingApprovalsAsync(ct)).GroupBy(r => r.QuoteVersionId))
        {
            var pending = quote.Select(r => (r.StepNo, r.DepartmentId)).ToList();
            foreach (var r in quote.Where(r => ApproverDirectory.IsOpen(r.StepNo, r.DepartmentId, pending)
                                               && user.Can(AppFunctions.QuoteApproval, PermissionAction.Approve, r.LegalEntityId)))
            {
                var target = new StepTarget(r.LegalEntityId, r.DepartmentId, r.RequiredRoleId, r.AssignedToId, r.OnBehalfOfId);
                var preparers = new HashSet<long> { r.OwnerUserId, r.VersionCreatedById ?? 0 };
                var authority = directory.MayDecide(user.UserId, target, preparers);
                if (!authority.Allowed || authority.Higher) continue;
                r.OnBehalfOfId = authority.OnBehalfOfId;
                r.ForwardTo = r.DepartmentId is not null && quote.Count(o => o.DepartmentId == r.DepartmentId) == 1
                    ? directory.ForwardRole(r.LegalEntityId, preparers)?.RoleName : null;
                r.CanDelegate = directory.CandidatesFor(user.UserId, target, preparers).Count > 0;
                rows.Add(r);
            }
        }
        if (!user.CanSeeBuyRates) rows.ForEach(r => r.MarginPct = r.MarginBase = r.ScopeMarginBase = null);
        return rows;
    }

    /// <summary>
    /// Steps still with people below the user, who may decide them directly: the whole quotation when the user has authority
    /// over every open step, else each department where that is so.
    /// </summary>
    public async Task<List<DirectApprovalRow>> DirectAsync(CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        if (!user.Can(AppFunctions.QuoteApproval, PermissionAction.Approve)) return [];
        var directory = await approverDirectory.LoadAsync(ct);
        var rows = new List<DirectApprovalRow>();
        foreach (var quote in (await quotes.ListPendingApprovalsAsync(ct)).GroupBy(r => r.QuoteVersionId))
        {
            var first = quote.First();
            if (!user.Can(AppFunctions.QuoteApproval, PermissionAction.Approve, first.LegalEntityId)) continue;
            var preparers = new HashSet<long> { first.OwnerUserId, first.VersionCreatedById ?? 0 };
            var pending = quote.Select(r => (r.StepNo, r.DepartmentId)).ToList();
            var authority = quote.ToDictionary(r => r.QuoteApprovalId, r => directory.MayDecide(user.UserId,
                new StepTarget(r.LegalEntityId, r.DepartmentId, r.RequiredRoleId, r.AssignedToId, r.OnBehalfOfId), preparers));
            var whole = quote.All(r => authority[r.QuoteApprovalId].Allowed);
            foreach (var part in whole ? [quote.ToList()] : quote.Where(r => r.DepartmentId is not null).GroupBy(r => r.DepartmentId).Select(g => g.ToList()))
            {
                if (part.Any(r => !authority[r.QuoteApprovalId].Allowed)) continue;
                // what the user can decide in the normal way is in the inbox
                var below = part.Where(r => authority[r.QuoteApprovalId].Higher).ToList();
                if (below.Count == 0) continue;
                var department = part.Select(r => r.DepartmentId).Distinct().Count() == 1 && part[0].DepartmentId is not null ? part[0] : null;
                rows.Add(new DirectApprovalRow(part.Select(r => r.QuoteApprovalId).ToList(), first.QuoteHeaderId, first.QuoteVersionId, first.QuoteNo, first.VersionNo, first.CustomerName,
                    department?.DepartmentName, department?.ScopeText,
                    string.Join(", ", below.Where(r => ApproverDirectory.IsOpen(r.StepNo, r.DepartmentId, pending)).Select(r => $"{r.DepartmentName} {r.RequiredRoleName}".Trim())),
                    string.Join("; ", part.SelectMany(r => r.TriggerReason?.Split("; ") ?? []).Distinct()),
                    department is null ? first.TotalSellBase : department.ScopeSellBase,
                    !user.CanSeeBuyRates ? null : department is null ? first.MarginBase : department.ScopeMarginBase,
                    first.RequestedByName, whole ? null : directory.ForwardRole(first.LegalEntityId, preparers)?.RoleName));
            }
        }
        return rows;
    }

    /// <summary>Decides one open step.</summary>
    public Task DecideAsync(long approvalId, ApprovalDecisionRequest req, CancellationToken ct = default) =>
        DecideCoreAsync([approvalId], req.Decision, req.Comment, reviewed: false, req.RowVersion, ct);

    /// <summary>Decides steps in place of the people below: an HOD without the Manager's review, or the GM without the departments.</summary>
    public Task DecideDirectlyAsync(DirectDecisionRequest req, CancellationToken ct = default) =>
        DecideCoreAsync(req.ApprovalIds.Distinct().ToList(), req.Decision, req.Comment, req.Reviewed, null, ct);

    private async Task DecideCoreAsync(IReadOnlyList<long> approvalIds, string decision, string? comment, bool reviewed, int? rowVersion, CancellationToken ct)
    {
        var user = await currentUser.GetAsync(ct);
        if (decision is not (ApprovalDecision.Approved or ApprovalDecision.Rejected or ApprovalDecision.Returned or ApprovalDecision.Forwarded))
            throw new BusinessRuleException("Decision must be APPROVED, REJECTED, RETURNED or FORWARDED.");
        if (decision != ApprovalDecision.Approved && string.IsNullOrWhiteSpace(comment))
            throw new BusinessRuleException("Say why the quote is rejected, returned or forwarded.");
        if (approvalIds.Count == 0) throw new BusinessRuleException("Choose the steps to decide.");

        await db.InTransactionAsync(async () =>
        {
            var (chosen, v, header, all) = await LoadStepsAsync(approvalIds, ct);
            var directory = await approverDirectory.LoadAsync(ct);
            var preparers = Preparers(v, header);
            if (preparers.Contains(user.UserId)) throw new ForbiddenException("You cannot approve your own quote.");
            user.Require(AppFunctions.QuoteApproval, PermissionAction.Approve, header.LegalEntityId);

            var rest = all.Where(a => a.Decision == ApprovalDecision.Pending && !chosen.Contains(a)).ToList();
            var restKeys = rest.Select(a => (a.StepNo, a.DepartmentId)).ToList();
            if (chosen.Any(s => !ApproverDirectory.IsOpen(s.StepNo, s.DepartmentId, restKeys)))
                throw new BusinessRuleException("An earlier approval step is still open.");
            var authority = chosen.ToDictionary(s => s, s => directory.MayDecide(user.UserId, Target(s, header), preparers));
            if (chosen.FirstOrDefault(s => !authority[s].Allowed) is { } refused)
                throw new ForbiddenException(refused.AssignedToId is not null ? "This step is assigned to another approver."
                    : refused.DepartmentId is not null ? "This step belongs to another department or role." : "Your role cannot approve this step.");
            var positive = decision is ApprovalDecision.Approved or ApprovalDecision.Forwarded;
            if (positive && !reviewed && authority.Values.Any(a => a.Higher))
                throw new BusinessRuleException("This is still waiting for review. Confirm that you reviewed it yourself to go ahead.");

            // the last step carries the decision; approving or forwarding also closes the reviews below it
            var last = chosen.MaxBy(s => s.StepNo)!;
            var forwardRole = decision != ApprovalDecision.Forwarded ? null
                : last.DepartmentId is null || chosen.Any(s => s.DepartmentId != last.DepartmentId) || rest.Any(s => s.DepartmentId == last.DepartmentId)
                    ? throw new BusinessRuleException("Only the last step of a department can be forwarded.")
                    : directory.ForwardRole(header.LegalEntityId, preparers) ?? throw new BusinessRuleException("There is nobody to forward this quote to.");
            foreach (var step in chosen)
            {
                step.Decision = step == last || decision == ApprovalDecision.Approved ? decision
                    : positive ? ApprovalDecision.Approved : ApprovalDecision.Cancelled;
                step.OnBehalfOfId = authority[step].OnBehalfOfId;
                step.DecidedById = user.UserId;
                step.DecidedAt = clock.Now;
                step.DecisionComment = authority[step].Higher && positive ? Truncate($"Decided directly. {comment}".Trim(), 1000) : comment;
                if (rowVersion is not null) step.RowVersion = rowVersion;
                await approvals.SaveAsync(step, user.UserId, ct);
            }

            var headerId = header.QuoteHeaderId!.Value;
            if (forwardRole is not null) rest = await ForwardAsync(last, rest, all, forwardRole, $"Forwarded by {user.FullName}: {comment}", user.UserId, ct);
            if (!positive)
            {
                foreach (var other in rest)
                {
                    other.Decision = ApprovalDecision.Cancelled;
                    await approvals.SaveAsync(other, user.UserId, ct);
                }
                var status = decision == ApprovalDecision.Rejected ? ApprovalStatus.Rejected : ApprovalStatus.Returned;
                await quotes.SetVersionStatusAsync(v.QuoteVersionId!.Value, VersionStatus.Draft, status, null, comment, user.UserId, ct);
            }
            else if (rest.Count == 0)
            {
                await quotes.SetVersionStatusAsync(v.QuoteVersionId!.Value, VersionStatus.Released, ApprovalStatus.Approved, null,
                    "All approvals given", user.UserId, ct);
                await events.PublishAsync(CrmEvents.VersionReleased, "QUOTE", headerId,
                    new { header.QuoteNo, v.QuoteVersionId, v.VersionNo }, user.UserId, ct);
            }
            else
            {
                await events.PublishAsync(CrmEvents.ApprovalRequested, "QUOTE", headerId,
                    new { header.QuoteNo, v.QuoteVersionId, v.VersionNo, next = ApproverDirectory.OpenSteps(rest) }, user.UserId, ct);
            }

            await events.PublishAsync(CrmEvents.ApprovalDecided, "QUOTE", headerId,
                new { header.QuoteNo, v.QuoteVersionId, last.StepNo, steps = chosen.Select(s => s.QuoteApprovalId), Decision = decision, Comment = comment, decidedBy = user.LoginName }, user.UserId, ct);
        }, ct);
    }

    /// <summary>Asks the higher role to approve the whole quotation: adds the reason to its open step, or adds the step.</summary>
    private async Task<List<QuoteApproval>> ForwardAsync(QuoteApproval from, List<QuoteApproval> rest, List<QuoteApproval> all, Role role, string reason, long userId, CancellationToken ct)
    {
        var step = rest.FirstOrDefault(s => s.DepartmentId is null && s.RequiredRoleId == role.RoleId)
                   ?? new QuoteApproval { QuoteVersionId = from.QuoteVersionId, StepNo = all.Max(s => s.StepNo) + 1, RequiredRoleId = role.RoleId };
        step.TriggerReason = Truncate(step.TriggerReason is null ? reason : $"{reason}; {step.TriggerReason}", 500);
        await approvals.SaveAsync(step, userId, ct);
        return rest.Contains(step) ? rest : [.. rest, step];
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    /// <summary>Hands one step to somebody else, who then decides on behalf of the user. The user can still decide it themselves.</summary>
    public async Task DelegateAsync(long approvalId, DelegateStepRequest req, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        await db.InTransactionAsync(async () =>
        {
            var (steps, v, header, all) = await LoadStepsAsync([approvalId], ct);
            var step = steps[0];
            if (!ApproverDirectory.OpenSteps(all).Contains(step)) throw new BusinessRuleException("An earlier approval step is still open.");
            user.Require(AppFunctions.QuoteApproval, PermissionAction.Approve, header.LegalEntityId);
            var directory = await approverDirectory.LoadAsync(ct);
            if (directory.CandidatesFor(user.UserId, Target(step, header), Preparers(v, header)).All(c => c.UserId != req.ToUserId))
                throw new ForbiddenException("You cannot hand this step to this person.");
            step.AssignedToId = req.ToUserId;
            step.OnBehalfOfId = user.UserId;
            step.RowVersion = req.RowVersion;
            await approvals.SaveAsync(step, user.UserId, ct);
            await events.PublishAsync(CrmEvents.ApprovalRequested, "QUOTE", header.QuoteHeaderId!.Value,
                new { header.QuoteNo, v.QuoteVersionId, v.VersionNo, next = new[] { step } }, user.UserId, ct);
        }, ct);
    }

    public async Task<List<DelegateCandidate>> DelegatesAsync(long approvalId, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        var step = await approvals.GetAsync(approvalId, ct) ?? throw new NotFoundException("Approval step not found.");
        var (v, header) = await QuoteOfAsync(step, ct);
        user.Require(AppFunctions.QuoteApproval, PermissionAction.Approve, header.LegalEntityId);
        return (await approverDirectory.LoadAsync(ct)).CandidatesFor(user.UserId, Target(step, header), Preparers(v, header));
    }

    /// <summary>Open steps of one version. Locks the version first: two departments deciding at once must see each other's result.</summary>
    private async Task<(List<QuoteApproval> Steps, QuoteVersion Version, QuoteHeader Header, List<QuoteApproval> All)> LoadStepsAsync(IReadOnlyList<long> approvalIds, CancellationToken ct)
    {
        var found = await approvals.GetAsync(approvalIds[0], ct) ?? throw new NotFoundException("Approval step not found.");
        await approvalData.LockVersionAsync(found.QuoteVersionId, ct);
        var all = await approvals.ListAsync(found.QuoteVersionId, ct: ct);
        var steps = all.Where(a => approvalIds.Contains(a.QuoteApprovalId!.Value)).ToList();
        if (steps.Count != approvalIds.Count) throw new BusinessRuleException("The steps must belong to one quote version.");
        if (steps.Any(s => s.Decision != ApprovalDecision.Pending)) throw new BusinessRuleException("This step has already been decided.");
        var (v, header) = await QuoteOfAsync(found, ct);
        if (v.VersionStatus != VersionStatus.PendingApproval) throw new BusinessRuleException("The version is no longer waiting for approval.");
        return (steps, v, header, all);
    }

    private async Task<(QuoteVersion Version, QuoteHeader Header)> QuoteOfAsync(QuoteApproval step, CancellationToken ct)
    {
        var v = await versions.GetAsync(step.QuoteVersionId, ct) ?? throw new NotFoundException("Quote version not found.");
        return (v, await headers.GetAsync(v.QuoteHeaderId, ct) ?? throw new NotFoundException("Quote not found."));
    }

    private static StepTarget Target(QuoteApproval step, QuoteHeader header) =>
        new(header.LegalEntityId, step.DepartmentId, step.RequiredRoleId, step.AssignedToId, step.OnBehalfOfId);

    private static HashSet<long> Preparers(QuoteVersion v, QuoteHeader header) => [header.OwnerUserId, v.CreatedById ?? 0];
}
