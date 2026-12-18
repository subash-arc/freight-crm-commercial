using Microsoft.Extensions.DependencyInjection;
using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Business.Services;

/// <summary>Who may change a group of tables through the generic entity API.</summary>
public enum EntityWriteAccess
{
    /// <summary>Any signed-in user (parties, contacts, CRM activity).</summary>
    AnyUser,
    /// <summary>Supervisor rank or above (rates, contracts, mapping templates).</summary>
    Supervisor,
    /// <summary>Administrators only (master data, users, roles, approval rules, webhooks).</summary>
    Admin
}

public sealed record EntityRegistration(string Route, Type Type, EntityWriteAccess WriteAccess);

/// <summary>
/// Generic list/get/save/delete for tables that need no workflow (master data, parties, contracts).
/// Quote tables are deliberately not here: they change only through the quote services.
/// </summary>
public sealed class EntityService(IServiceProvider sp, ICurrentUserAccessor currentUser)
{
    public async Task<List<T>> ListAsync<T>(long? parentId, bool activeOnly, CancellationToken ct) where T : AuditedEntity, new() =>
        await sp.GetRequiredService<ICrudRepository<T>>().ListAsync(parentId, activeOnly, ct);

    public async Task<T?> GetAsync<T>(long id, CancellationToken ct) where T : AuditedEntity, new() =>
        await sp.GetRequiredService<ICrudRepository<T>>().GetAsync(id, ct);

    public async Task<T> SaveAsync<T>(T entity, EntityWriteAccess access, CancellationToken ct) where T : AuditedEntity, new()
    {
        var user = await EnsureCanWriteAsync(access, ct);
        return await sp.GetRequiredService<ICrudRepository<T>>().SaveAsync(entity, user.UserId, ct);
    }

    public async Task DeleteAsync<T>(long id, int rowVersion, EntityWriteAccess access, CancellationToken ct) where T : AuditedEntity, new()
    {
        var user = await EnsureCanWriteAsync(access, ct);
        await sp.GetRequiredService<ICrudRepository<T>>().DeleteAsync(id, rowVersion, user.UserId, ct);
    }

    private async Task<CurrentUser> EnsureCanWriteAsync(EntityWriteAccess access, CancellationToken ct)
    {
        var user = await currentUser.GetAsync(ct);
        var ok = access switch
        {
            EntityWriteAccess.AnyUser => true,
            EntityWriteAccess.Supervisor => user.IsAdmin || user.Roles.Any(r => r.RankNo >= 2),
            _ => user.IsAdmin
        };
        return ok ? user : throw new ForbiddenException("You do not have permission to change this data.");
    }
}
