namespace Trident.Crm.Models.Common;

public sealed record UserRoleGrant(long RoleId, string RoleCode, int RankNo, bool CanApprove, bool CanSeeBuyRates, long LegalEntityId);

/// <summary>The signed-in user as the business layer sees it (resolved from CRM_APP_USER and CRM_USER_ROLE).</summary>
public sealed class CurrentUser
{
    public long UserId { get; init; }
    public string LoginName { get; init; } = "";
    public string FullName { get; init; } = "";
    public long LegalEntityId { get; init; }
    public long? LineManagerId { get; init; }
    public IReadOnlyList<UserRoleGrant> Roles { get; init; } = [];

    public bool IsAdmin => Roles.Any(r => r.RoleCode == RoleCodes.Admin);
    public bool CanSeeBuyRates => IsAdmin || Roles.Any(r => r.CanSeeBuyRates);
    public int RankIn(long legalEntityId) =>
        Roles.Where(r => r.LegalEntityId == legalEntityId && r.CanApprove).Select(r => r.RankNo).DefaultIfEmpty(0).Max();
    public bool HasRole(string code) => Roles.Any(r => r.RoleCode == code);
}
