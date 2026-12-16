using Oracle.ManagedDataAccess.Client;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.Models.Common;

namespace Trident.Crm.DataAccess.Repositories;

/// <summary>
/// Convention-based access to the generated SAVE_/GET_/LIST_/DELETE_ procedures of any CRM_ table.
/// One open-generic registration serves every entity class carrying [CrmTable].
/// </summary>
public interface ICrudRepository<T> where T : AuditedEntity, new()
{
    Task<T?> GetAsync(long id, CancellationToken ct = default);
    /// <summary>Children of a parent (tables with a Parent) or all rows (masters, optionally active only).</summary>
    Task<List<T>> ListAsync(long? parentId = null, bool activeOnly = true, CancellationToken ct = default);
    /// <summary>Insert (id null) or update (id + RowVersion). Sets the new id and RowVersion on the entity.</summary>
    Task<T> SaveAsync(T entity, long userId, CancellationToken ct = default);
    Task DeleteAsync(long id, int rowVersion, long userId, CancellationToken ct = default);
}

public sealed class CrudRepository<T>(IDbSession session) : RepositoryBase(session), ICrudRepository<T>
    where T : AuditedEntity, new()
{
    private static readonly EntityMap Map = EntityMap.For<T>();

    public async Task<T?> GetAsync(long id, CancellationToken ct = default)
    {
        var rows = await QueryAsync<T>(Map.Procedure("GET"), c => c.In(Map.Key.Parameter, id), ct);
        return rows.FirstOrDefault();
    }

    public Task<List<T>> ListAsync(long? parentId = null, bool activeOnly = true, CancellationToken ct = default)
    {
        return QueryAsync<T>(Map.Procedure("LIST"), cmd =>
        {
            if (Map.Table.Parent is { } parent)
            {
                if (parentId is null) throw new ArgumentException($"{Map.Table.Name} is listed by {parent}; pass the parent id.");
                cmd.In("p_" + parent.ToLowerInvariant(), parentId.Value);
            }
            else if (Map.Table.HasActiveFilter)
            {
                cmd.In("p_active_only", activeOnly ? 1 : 0);
            }
        }, ct);
    }

    public async Task<T> SaveAsync(T entity, long userId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Map.Procedure("SAVE"), ct);
        var id = cmd.InOut(Map.Key.Parameter, OracleDbType.Int64, Map.Key.Property.GetValue(entity));
        var rv = cmd.InOut("p_row_version", OracleDbType.Int32, entity.RowVersion);
        foreach (var col in Map.Saveable)
            cmd.In(col.Parameter, col.Property.GetValue(entity), col.IsClob);
        cmd.In("p_user_id", userId);

        await ExecuteAsync(cmd, ct);

        Map.Key.Property.SetValue(entity, id.AsLong());
        entity.RowVersion = (int?)rv.AsLong();
        return entity;
    }

    public async Task DeleteAsync(long id, int rowVersion, long userId, CancellationToken ct = default)
    {
        if (!Map.Table.Deletable)
            throw new InvalidOperationException($"{Map.Table.Name} rows are deactivated, not deleted.");
        await using var cmd = await Session.CreateProcedureAsync(Map.Procedure("DELETE"), ct);
        cmd.In(Map.Key.Parameter, id);
        cmd.In("p_row_version", rowVersion);
        cmd.In("p_user_id", userId);
        await ExecuteAsync(cmd, ct);
    }
}
