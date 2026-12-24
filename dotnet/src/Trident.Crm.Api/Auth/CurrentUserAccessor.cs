using System.Security.Claims;
using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Api.Auth;

/// <summary>
/// Resolves the authenticated principal to a CRM_APP_USER row and its roles, once per request.
/// The login is taken from the "preferred_username" (Entra v2 token), "upn" or "unique_name" (v1 token) or name claim (test users).
/// </summary>
public sealed class CurrentUserAccessor(IHttpContextAccessor http, IMasterRepository master) : ICurrentUserAccessor
{
    private CurrentUser? _user;

    public async Task<CurrentUser> GetAsync(CancellationToken ct = default)
    {
        if (_user is not null) return _user;
        var principal = http.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true) throw new ForbiddenException("Sign in first.");

        var login = principal.FindFirstValue("preferred_username") ?? principal.FindFirstValue("upn") ?? principal.FindFirstValue("unique_name")
                    ?? principal.FindFirstValue(ClaimTypes.Name) ?? principal.Identity.Name
                    ?? throw new ForbiddenException("The token has no user name.");
        var (user, roles) = await master.GetUserByLoginAsync(login, ct);
        if (user is null) throw new ForbiddenException($"'{login}' is not set up as a CRM user.");

        _user = new CurrentUser
        {
            UserId = user.AppUserId!.Value,
            LoginName = user.LoginName,
            FullName = user.FullName,
            LegalEntityId = user.LegalEntityId,
            LineManagerId = user.LineManagerId,
            Roles = roles,
            Permissions = await master.ListLoginPermissionsAsync(login, ct)
        };
        return _user;
    }
}
