using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Business.Services;

/// <summary>Reads and changes what each role may do (administrators only).</summary>
public sealed class PermissionService(
    IDbSession db,
    ICurrentUserAccessor currentUser,
    IMasterRepository master,
    ICrudRepository<Role> roles,
    ICrudRepository<AppFunction> functions,
    ICrudRepository<RolePermission> permissions)
{
    public async Task<PermissionTable> GetAsync(CancellationToken ct = default)
    {
        await RequireAdminAsync(ct);
        return new PermissionTable(await roles.ListAsync(activeOnly: true, ct: ct), await functions.ListAsync(ct: ct),
            await master.ListRolePermissionsAsync(ct));
    }

    /// <summary>
    /// Saves the changed cells, all or nothing. Send back the id and row version of an existing cell; when someone else
    /// changed it meanwhile the save is refused with 409.
    /// </summary>
    public async Task<PermissionTable> SaveAsync(IReadOnlyList<RolePermission> changed, CancellationToken ct = default)
    {
        var user = await RequireAdminAsync(ct);
        var byId = (await functions.ListAsync(ct: ct)).ToDictionary(f => f.AppFunctionId!.Value);
        var known = (await roles.ListAsync(activeOnly: false, ct: ct)).ToDictionary(r => r.RoleId!.Value);
        await db.InTransactionAsync(async () =>
        {
            foreach (var p in changed)
            {
                if (!byId.TryGetValue(p.AppFunctionId, out var f)) throw new BusinessRuleException("Unknown function.");
                if (!known.TryGetValue(p.RoleId, out var role)) throw new BusinessRuleException("Unknown role.");
                if (role.RoleCode == RoleCodes.Admin) throw new BusinessRuleException("The administrator role always has full access and cannot be changed here.");
                await permissions.SaveAsync(Fit(p, f), user.UserId, ct);
            }
        }, ct);
        return await GetAsync(ct);
    }

    /// <summary>Drops ticks the function does not have, and adds View when something else is ticked: nobody can edit what they cannot see.</summary>
    public static RolePermission Fit(RolePermission p, AppFunction f)
    {
        p.CanCreate &= f.HasCreate;
        p.CanEdit &= f.HasEdit;
        p.CanApprove &= f.HasApprove;
        p.CanView = f.HasView && (p.CanView || p.CanCreate || p.CanEdit || p.CanApprove);
        return p;
    }

    private async Task<CurrentUser> RequireAdminAsync(CancellationToken ct)
    {
        var user = await currentUser.GetAsync(ct);
        return user.IsAdmin ? user : throw new ForbiddenException("Administrators only.");
    }
}
