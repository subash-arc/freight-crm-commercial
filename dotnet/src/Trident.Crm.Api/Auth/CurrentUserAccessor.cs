using System.Security.Claims;
using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Api.Auth;

/// <summary>
/// Resolves the authenticated principal to a CRM_APP_USER row, the legal entity chosen at sign-in and the roles in it, once per request.
/// The login is taken from the "preferred_username" (Entra v2 token), "upn" or "unique_name" (v1 token) or name claim (test users).
/// The entity comes with every request in the X-Legal-Entity header and counts only when the user has a role in it today.
/// </summary>
public sealed class CurrentUserAccessor(IHttpContextAccessor http, IMasterRepository master, ICrudRepository<LegalEntity> entities, IEntityClock clock)
    : ICurrentUserAccessor
{
    public const string EntityHeader = "X-Legal-Entity";
    /// <summary>Set by the API itself for an inbound webhook, which runs in the entity from its settings.</summary>
    public const string EntityClaim = "crm_legal_entity";

    private CurrentUser? _user;

    public async Task<CurrentUser> GetAsync(CancellationToken ct = default)
    {
        if (_user is not null) return _user;
        var login = Login();
        var configured = http.HttpContext!.User.FindFirstValue(EntityClaim);
        if (!long.TryParse(configured ?? http.HttpContext.Request.Headers[EntityHeader].FirstOrDefault(), out var entityId))
            throw new ForbiddenException("Choose the legal entity you want to work in.");
        var entity = (await entities.ListAsync(activeOnly: true, ct: ct)).FirstOrDefault(e => e.LegalEntityId == entityId)
                     ?? throw new ForbiddenException("This legal entity is not in use. Choose another one.");

        await clock.UseAsync(entity.TimeZone, ct); // before the roles: they start and end on the entity's own date
        var (user, roles) = await UserAsync(login, ct);
        roles = roles.Where(r => r.LegalEntityId == entityId).ToList();
        if (roles.Count == 0 && configured is null) throw new ForbiddenException($"You have no role in {entity.EntityName}.");

        _user = new CurrentUser
        {
            UserId = user.AppUserId!.Value,
            LoginName = user.LoginName,
            FullName = user.FullName,
            LegalEntityId = entityId,
            EntityCode = entity.EntityCode,
            EntityName = entity.EntityName,
            TimeZone = entity.TimeZone,
            LineManagerId = user.LineManagerId,
            Roles = roles,
            Permissions = (await master.ListLoginPermissionsAsync(login, ct)).Where(p => p.LegalEntityId == entityId).ToList()
        };
        return _user;
    }

    public async Task<List<EntityChoice>> ListEntitiesAsync(CancellationToken ct = default)
    {
        var (_, roles) = await UserAsync(Login(), ct);
        return (await entities.ListAsync(activeOnly: true, ct: ct)).Where(e => roles.Any(r => r.LegalEntityId == e.LegalEntityId))
            .Select(e => new EntityChoice(e.LegalEntityId!.Value, e.EntityCode, e.EntityName, e.TimeZone)).ToList();
    }

    private string Login()
    {
        var principal = http.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true) throw new ForbiddenException("Sign in first.");
        return principal.FindFirstValue("preferred_username") ?? principal.FindFirstValue("upn") ?? principal.FindFirstValue("unique_name")
               ?? principal.FindFirstValue(ClaimTypes.Name) ?? principal.Identity.Name
               ?? throw new ForbiddenException("The token has no user name.");
    }

    private async Task<(AppUser User, List<UserRoleGrant> Roles)> UserAsync(string login, CancellationToken ct)
    {
        var (user, roles) = await master.GetUserByLoginAsync(login, ct);
        return (user ?? throw new ForbiddenException($"'{login}' is not set up as a CRM user."), roles);
    }
}
