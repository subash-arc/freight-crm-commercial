namespace Trident.Crm.Models.Common;

public sealed record UserRoleGrant(long RoleId, string RoleCode, int RankNo, bool CanApprove, bool CanSeeBuyRates, long LegalEntityId);

/// <summary>A legal entity the user has a role in and can choose when signing in.</summary>
public sealed record EntityChoice(long LegalEntityId, string EntityCode, string EntityName, string TimeZone);

/// <summary>
/// The signed-in user as the business layer sees it (resolved from CRM_APP_USER and CRM_USER_ROLE), working in the one legal
/// entity chosen at sign-in. Roles and permissions are those of that entity.
/// </summary>
public sealed class CurrentUser
{
    public long UserId { get; init; }
    public string LoginName { get; init; } = "";
    public string FullName { get; init; } = "";
    /// <summary>The legal entity chosen at sign-in, not the one on the user record.</summary>
    public long LegalEntityId { get; init; }
    public string EntityCode { get; init; } = "";
    public string EntityName { get; init; } = "";
    public string TimeZone { get; init; } = "";
    public long? LineManagerId { get; init; }
    public IReadOnlyList<UserRoleGrant> Roles { get; init; } = [];
    public IReadOnlyList<PermissionGrant> Permissions { get; init; } = [];

    public bool IsAdmin => Roles.Any(r => r.RoleCode == RoleCodes.Admin);
    public bool CanSeeBuyRates => Can(AppFunctions.QuoteCost, PermissionAction.View);

    /// <summary>
    /// Whether the user's roles allow the action. Never for a record of another legal entity than the chosen one, whoever the
    /// user is: it would be recorded in the wrong entity's time. Administrators may do everything else except approve
    /// quotations, which needs a role with that right.
    /// </summary>
    public bool Can(string function, PermissionAction action, long? legalEntityId = null) =>
        IsHere(legalEntityId) && ((IsAdmin && function != AppFunctions.QuoteApproval)
            || Permissions.Any(p => p.FunctionCode == function && p.LegalEntityId == LegalEntityId && p.Allows(action)));

    /// <summary>The record belongs to the chosen legal entity, or to none.</summary>
    public bool IsHere(long? legalEntityId) => legalEntityId is null || legalEntityId == LegalEntityId;

    public int RankIn(long legalEntityId) =>
        Roles.Where(r => r.LegalEntityId == legalEntityId && r.CanApprove).Select(r => r.RankNo).DefaultIfEmpty(0).Max();
    public bool HasRole(string code) => Roles.Any(r => r.RoleCode == code);
}
