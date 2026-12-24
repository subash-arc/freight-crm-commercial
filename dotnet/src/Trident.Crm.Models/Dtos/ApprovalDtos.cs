namespace Trident.Crm.Models.Dtos;

/// <summary>A role that lets a user approve quotations today.</summary>
public sealed class ApproverRole
{
    public long AppUserId { get; set; }
    public string FullName { get; set; } = "";
    public long LegalEntityId { get; set; }
    public long RoleId { get; set; }
    public int RankNo { get; set; }
}

public sealed record DelegateCandidate(long UserId, string FullName);

/// <summary>Something a user approves (a role in a department, or for the whole quotation) and who they may delegate it to.</summary>
public sealed record DelegationOption(long LegalEntityId, long RoleId, long? DepartmentId, IReadOnlyList<DelegateCandidate> Candidates);

/// <param name="FromUserId">Empty = the signed-in user. Only an administrator may set up a delegation for someone else.</param>
public sealed record CreateDelegationRequest(long? FromUserId, long LegalEntityId, long RoleId, long? DepartmentId, long ToUserId,
    DateTime ValidFrom, DateTime? ValidTo, string? Reason);

public sealed record EndDelegationRequest(int RowVersion);
public sealed record DelegateStepRequest(long ToUserId, int RowVersion);

/// <summary>Steps waiting for somebody below the signed-in user, who may decide them all at once: one department, or the whole quotation.</summary>
public sealed record DirectApprovalRow(IReadOnlyList<long> ApprovalIds, long QuoteHeaderId, long QuoteVersionId, string QuoteNo, int VersionNo, string CustomerName,
    string? DepartmentName, string? ScopeText, string WaitingFor, string? TriggerReason, decimal? SellBase, decimal? MarginBase,
    string? RequestedByName, string? ForwardTo);

/// <param name="ApprovalIds">Exactly the open steps the user was shown; refused when the quotation was submitted again since.</param>
/// <param name="Reviewed">The user did the review of the people below. Required to approve or forward.</param>
public sealed record DirectDecisionRequest(IReadOnlyList<long> ApprovalIds, string Decision, string? Comment, bool Reviewed);
