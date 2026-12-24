using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Business.Approval;

/// <summary>What decides who may take an approval step.</summary>
public sealed record StepTarget(long LegalEntityId, long? DepartmentId, long? RoleId, long? AssignedToId = null, long? OnBehalfOfId = null);

/// <param name="OnBehalfOfId">The approver whose delegation the user acts under; null when acting in their own right.</param>
/// <param name="Higher">The step is meant for somebody below the user, who may decide it in their place.</param>
public sealed record StepAuthority(bool Allowed, long? OnBehalfOfId = null, bool Higher = false);

/// <summary>
/// Who may approve what today: roles, departments and delegations. Roles, steps and delegation rules are data, so a new
/// role or an extra step needs no change here. No database access, so every rule can be unit tested.
///
/// A department step is for the people who hold exactly the step's role in that department. A step for the whole
/// quotation is for its role or any role ranked above it. A higher role in the department, and a role that approves whole
/// quotations (GM), may decide a department step in place of the people it is meant for. Nobody approves a quotation they prepared, also not through a delegation.
/// </summary>
public sealed class ApproverDirectory(IReadOnlyCollection<Role> roles, IReadOnlyCollection<ApproverRole> approvers,
    IReadOnlyCollection<DepartmentMember> members, IReadOnlyCollection<ApprovalDelegation> delegations,
    IReadOnlyCollection<DelegationRule> delegationRules, IReadOnlyCollection<ApprovalRule> approvalRules, DateTime today)
{
    private readonly Dictionary<long, Role> _roles = roles.ToDictionary(r => r.RoleId!.Value);

    private int Rank(long? roleId) => roleId is { } id && _roles.TryGetValue(id, out var r) ? r.RankNo : int.MaxValue;
    private string RoleName(long? roleId) => roleId is { } id && _roles.TryGetValue(id, out var r) ? r.RoleName : "approver";

    // ------------------------------------------------------------------ who may decide

    private IEnumerable<long> Holders(long legalEntityId, long? departmentId, long? roleId)
    {
        var inEntity = approvers.Where(a => a.LegalEntityId == legalEntityId);
        if (departmentId is null) return inEntity.Where(a => a.RankNo >= Rank(roleId)).Select(a => a.AppUserId).Distinct();
        var mayApprove = inEntity.Select(a => a.AppUserId).ToHashSet();
        return members.Where(m => m.LegalEntityId == legalEntityId && m.DepartmentId == departmentId && m.RoleId == roleId && mayApprove.Contains(m.AppUserId))
            .Select(m => m.AppUserId).Distinct();
    }

    public StepAuthority MayDecide(long userId, StepTarget step, IReadOnlySet<long> preparers)
    {
        if (preparers.Contains(userId)) return new StepAuthority(false);
        if (step.AssignedToId is { } assignee)
        {
            // handed to one person; the one who handed it over can still take it back
            if (userId == assignee) return new StepAuthority(true, step.OnBehalfOfId);
            if (userId == step.OnBehalfOfId) return new StepAuthority(true);
        }
        else if (Holds(userId, step)) return new StepAuthority(true);

        var received = delegations.Where(d => d.ToUserId == userId && InForce(d) && d.LegalEntityId == step.LegalEntityId && !preparers.Contains(d.FromUserId)).ToList();
        if (step.AssignedToId is null && received.FirstOrDefault(d => Covers(d, step) && Holds(d.FromUserId, step)) is { } same)
            return new StepAuthority(true, same.FromUserId);

        if (RolesAbove(userId, step).Any()) return new StepAuthority(true, Higher: true);
        return received.FirstOrDefault(d => RolesAbove(d.FromUserId, step).Contains((d.DepartmentId, d.RoleId))) is { } above
            ? new StepAuthority(true, above.FromUserId, Higher: true) : new StepAuthority(false);
    }

    private bool Holds(long userId, StepTarget step) => Holders(step.LegalEntityId, step.DepartmentId, step.RoleId).Contains(userId);

    private bool Covers(ApprovalDelegation d, StepTarget step) =>
        d.DepartmentId == step.DepartmentId && (d.DepartmentId is null ? Rank(d.RoleId) >= Rank(step.RoleId) : d.RoleId == step.RoleId);

    /// <summary>The user's roles above the step: a higher role in its department, or one that approves whole quotations.</summary>
    private IEnumerable<(long? DepartmentId, long RoleId)> RolesAbove(long userId, StepTarget step)
    {
        var own = approvers.Where(a => a.AppUserId == userId && a.LegalEntityId == step.LegalEntityId).ToList();
        if (own.Count == 0 || (step.DepartmentId is null && step.AssignedToId is null)) return [];
        var inDepartment = members.Where(m => m.AppUserId == userId && m.LegalEntityId == step.LegalEntityId && m.DepartmentId == step.DepartmentId
            && step.RoleId is not null && Rank(m.RoleId) > Rank(step.RoleId) && _roles.ContainsKey(m.RoleId)).Select(m => ((long?)m.DepartmentId, m.RoleId));
        return inDepartment.Concat(own.Where(a => a.RankNo >= WholeQuoteRank).Select(a => ((long?)null, a.RoleId)));
    }

    private bool InForce(ApprovalDelegation d) => d.IsActive && d.ValidFrom.Date <= today && (d.ValidTo is null || d.ValidTo.Value.Date >= today);

    /// <summary>
    /// A step waits for the earlier steps of its own department and for earlier steps on the whole quotation, so one
    /// department does not hold up another. A step on the whole quotation waits for everything before it.
    /// </summary>
    public static bool IsOpen(int stepNo, long? departmentId, IEnumerable<(int StepNo, long? DepartmentId)> pending) =>
        !pending.Any(p => p.StepNo < stepNo && (departmentId is null || p.DepartmentId is null || p.DepartmentId == departmentId));

    public static List<QuoteApproval> OpenSteps(IEnumerable<QuoteApproval> steps)
    {
        var pending = steps.Where(s => s.Decision == ApprovalDecision.Pending).ToList();
        var keys = pending.Select(s => (s.StepNo, s.DepartmentId)).ToList();
        return pending.Where(s => IsOpen(s.StepNo, s.DepartmentId, keys)).ToList();
    }

    // ------------------------------------------------------------------ routing at submission

    /// <summary>
    /// Makes sure somebody can take every step. A department without a (free) person in the step's role passes it to its next
    /// higher role, and when it has none to the role that approves whole quotations. Steps that then land on the same role
    /// become one. Stops when nobody is left.
    /// </summary>
    public List<ApprovalStep> Route(IEnumerable<ApprovalStep> steps, long legalEntityId, IReadOnlySet<long> preparers) =>
        steps.Select(s => Route(s, legalEntityId, preparers))
            .GroupBy(s => (s.DepartmentId, s.RequiredRoleId, s.AssignedToId))
            .Select(g => g.Count() == 1 ? g.First() : Merge(g.ToList()))
            .OrderBy(s => s.StepNo).ToList();

    private ApprovalStep Route(ApprovalStep step, long entity, IReadOnlySet<long> preparers)
    {
        if (step.AssignedToId is not null) return step;
        bool Free(long? departmentId, long? roleId) => Holders(entity, departmentId, roleId).Any(u => !preparers.Contains(u));
        if (step.DepartmentId is null)
            return Free(null, step.RequiredRoleId) ? step
                : throw new BusinessRuleException($"Nobody else can approve this quote as {RoleName(step.RequiredRoleId)}. You cannot approve your own quote, so another person needs that role.");

        var higher = roles.Where(r => r.IsActive && r.RankNo >= Rank(step.RequiredRoleId) && r.RoleId != step.RequiredRoleId).OrderBy(r => r.RankNo).ToList();
        if (Free(step.DepartmentId, step.RequiredRoleId)) return step;
        var missing = $"No other {RoleName(step.RequiredRoleId)} in {step.DepartmentName}";
        if (higher.FirstOrDefault(r => Free(step.DepartmentId, r.RoleId)) is { } next)
            return step with { RequiredRoleId = next.RoleId, Reason = $"{step.Reason}; {missing}" };
        if (higher.FirstOrDefault(r => r.RankNo >= WholeQuoteRank && Free(null, r.RoleId)) is { } last)
            return step with { RequiredRoleId = last.RoleId, DepartmentId = null, Reason = $"{step.Reason}; {missing}" };
        throw new BusinessRuleException($"{missing} can approve this quote. Ask your administrator to add one under Master data > Departments, with a role that approves quotations.");
    }

    /// <summary>The later step stays, because it waits for the others. What it covers is joined; the amounts are then those of the quote.</summary>
    private static ApprovalStep Merge(List<ApprovalStep> steps)
    {
        var last = steps.MaxBy(s => s.StepNo)!;
        var scopes = steps.Select(s => s.ScopeText).Distinct().ToList();
        return last with
        {
            Reason = string.Join("; ", steps.SelectMany(s => s.Reason.Split("; ")).Distinct()),
            ScopeText = scopes.Contains(null) ? null : string.Join(", ", scopes.SelectMany(s => s!.Split(", ")).Distinct()),
            SellBase = scopes.Count == 1 ? last.SellBase : null,
            MarginBase = scopes.Count == 1 ? last.MarginBase : null
        };
    }

    /// <summary>From this rank up a role approves whole quotations: the lowest one a rule (active or not) names for them, above every department role.</summary>
    private int WholeQuoteRank { get; } = WholeRank(roles, approvalRules);

    private static int WholeRank(IEnumerable<Role> roles, IReadOnlyCollection<ApprovalRule> rules)
    {
        var rank = roles.ToDictionary(r => r.RoleId!.Value, r => r.RankNo);
        IEnumerable<int> Named(string type) => rules.Where(r => r.ApproverType == type && r.RequiredRoleId is { } id && rank.ContainsKey(id)).Select(r => rank[r.RequiredRoleId!.Value]);
        var top = Named("DEPARTMENT").DefaultIfEmpty(0).Max();
        return Named("ROLE").Where(r => r > top).DefaultIfEmpty(int.MaxValue).Min();
    }

    /// <summary>The role a department can forward a step to, when somebody other than the preparers has it.</summary>
    public Role? ForwardRole(long legalEntityId, IReadOnlySet<long> preparers) =>
        roles.Where(r => r.IsActive && r.RankNo >= WholeQuoteRank).OrderBy(r => r.RankNo)
            .FirstOrDefault(r => Holders(legalEntityId, null, r.RoleId).Any(u => !preparers.Contains(u)));

    // ------------------------------------------------------------------ delegation

    /// <summary>What the user approves in their own right and may delegate, with the people allowed to receive it.</summary>
    public List<DelegationOption> OptionsFor(long userId)
    {
        var own = members.Where(m => m.AppUserId == userId && Holders(m.LegalEntityId, m.DepartmentId, m.RoleId).Contains(userId))
            .Select(m => (m.LegalEntityId, m.RoleId, DepartmentId: (long?)m.DepartmentId))
            .Concat(approvers.Where(a => a.AppUserId == userId && a.RankNo >= WholeQuoteRank).Select(a => (a.LegalEntityId, a.RoleId, DepartmentId: (long?)null)));
        return own.Distinct()
            .Select(o => new DelegationOption(o.LegalEntityId, o.RoleId, o.DepartmentId, Candidates(userId, o.LegalEntityId, o.RoleId, o.DepartmentId)))
            .Where(o => o.Candidates.Count > 0).ToList();
    }

    /// <summary>Who may take one step over from the user; empty when the user does not hold it in their own right.</summary>
    public List<DelegateCandidate> CandidatesFor(long userId, StepTarget step, IReadOnlySet<long> preparers)
    {
        if (step.AssignedToId is not null || preparers.Contains(userId)
            || !Holders(step.LegalEntityId, step.DepartmentId, step.RoleId).Contains(userId)) return [];
        var role = step.DepartmentId is not null ? step.RoleId
            : approvers.Where(a => a.AppUserId == userId && a.LegalEntityId == step.LegalEntityId && a.RankNo >= Rank(step.RoleId)).MinBy(a => a.RankNo)?.RoleId;
        return role is not { } from ? []
            : Candidates(userId, step.LegalEntityId, from, step.DepartmentId).Where(c => !preparers.Contains(c.UserId)).ToList();
    }

    private List<DelegateCandidate> Candidates(long fromUserId, long legalEntityId, long roleId, long? departmentId)
    {
        var inEntity = approvers.Where(a => a.LegalEntityId == legalEntityId && a.AppUserId != fromUserId).ToList();
        var ids = new HashSet<long>();
        foreach (var rule in delegationRules.Where(r => r.IsActive && r.FromRoleId == roleId))
        {
            ids.UnionWith(departmentId is null
                ? inEntity.Where(a => a.RoleId == rule.ToRoleId).Select(a => a.AppUserId)
                : members.Where(m => m.LegalEntityId == legalEntityId && m.RoleId == rule.ToRoleId && (!rule.SameDepartment || m.DepartmentId == departmentId))
                    .Select(m => m.AppUserId));
        }
        return inEntity.Where(a => ids.Contains(a.AppUserId)).DistinctBy(a => a.AppUserId).OrderBy(a => a.FullName)
            .Select(a => new DelegateCandidate(a.AppUserId, a.FullName)).ToList();
    }
}
