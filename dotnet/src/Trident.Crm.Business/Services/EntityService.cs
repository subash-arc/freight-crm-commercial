using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Rates;

namespace Trident.Crm.Business.Services;

/// <summary>A table of the generic API and who may use it.</summary>
/// <param name="Function">Permission function that covers changes; null = administrators only.</param>
/// <param name="GuardRead">Reading needs the function too. Off for lists every screen looks names up in.</param>
public sealed record EntityRegistration(string Route, Type Type, string? Function, bool GuardRead);

/// <summary>
/// Generic list/get/save/delete for tables that need no workflow (master data, parties, contracts).
/// Quote tables are deliberately not here: they change only through the quote services.
/// A row that names a legal entity needs the permission in that entity.
/// </summary>
public sealed class EntityService(IServiceProvider sp, ICurrentUserAccessor currentUser)
{
    public async Task<List<T>> ListAsync<T>(EntityRegistration reg, long? parentId, bool activeOnly, CancellationToken ct) where T : AuditedEntity, new()
    {
        var user = await currentUser.GetAsync(ct);
        if (reg.GuardRead) Require(user, reg, PermissionAction.View);
        // rates belong to the company of their contract
        if (typeof(T) == typeof(ContractRate) && parentId is { } contractId && await ContractEntityAsync(contractId, ct) is { } owner)
            Require(user, reg, PermissionAction.View, owner);
        var rows = await Repo<T>().ListAsync(parentId, activeOnly, ct);
        return !reg.GuardRead || reg.Function is null ? rows
            : rows.Where(r => EntityOf(r) is not { } entity || user.Can(reg.Function, PermissionAction.View, entity)).ToList();
    }

    public async Task<T?> GetAsync<T>(EntityRegistration reg, long id, CancellationToken ct) where T : AuditedEntity, new()
    {
        var user = await currentUser.GetAsync(ct);
        if (reg.GuardRead) Require(user, reg, PermissionAction.View);
        var row = await Repo<T>().GetAsync(id, ct);
        if (row is not null && reg.GuardRead) Require(user, reg, PermissionAction.View, await OwnerAsync(row, ct));
        return row;
    }

    public async Task<T> SaveAsync<T>(EntityRegistration reg, T entity, CancellationToken ct) where T : AuditedEntity, new()
    {
        var user = await currentUser.GetAsync(ct);
        var id = (long?)EntityMap.For<T>().Key.Property.GetValue(entity);
        var action = id is null ? PermissionAction.Create : PermissionAction.Edit;
        Require(user, reg, action, await OwnerAsync(entity, ct));
        if (entity is LegalEntity le && !TimeZones.IsValid(le.TimeZone))
            throw new BusinessRuleException("Enter the time zone of the legal entity as a region name, for example Asia/Dubai or Asia/Riyadh.");
        // moving a row to another company needs the permission on both sides
        if (id is { } existing && await Repo<T>().GetAsync(existing, ct) is { } before)
            Require(user, reg, action, await OwnerAsync(before, ct));
        return await Repo<T>().SaveAsync(entity, user.UserId, ct);
    }

    public async Task DeleteAsync<T>(EntityRegistration reg, long id, int rowVersion, CancellationToken ct) where T : AuditedEntity, new()
    {
        var user = await currentUser.GetAsync(ct);
        Require(user, reg, PermissionAction.Edit);
        if (await Repo<T>().GetAsync(id, ct) is { } row) Require(user, reg, PermissionAction.Edit, await OwnerAsync(row, ct));
        await Repo<T>().DeleteAsync(id, rowVersion, user.UserId, ct);
    }

    private ICrudRepository<T> Repo<T>() where T : AuditedEntity, new() => sp.GetRequiredService<ICrudRepository<T>>();

    private static void Require(CurrentUser user, EntityRegistration reg, PermissionAction action, long? legalEntityId = null)
    {
        if (reg.Function is { } function) user.Require(function, action, legalEntityId);
        else if (!user.IsAdmin) throw new ForbiddenException("Administrators only.");
    }

    private async Task<long?> OwnerAsync(object row, CancellationToken ct) =>
        row is ContractRate rate ? await ContractEntityAsync(rate.ContractId, ct) : EntityOf(row);

    private async Task<long?> ContractEntityAsync(long contractId, CancellationToken ct) =>
        (await Repo<Contract>().GetAsync(contractId, ct))?.LegalEntityId;

    private static long? EntityOf(object row) =>
        row.GetType().GetProperty("LegalEntityId") is { } p && p.GetCustomAttribute<CrmKeyAttribute>() is null ? (long?)p.GetValue(row) : null;
}
