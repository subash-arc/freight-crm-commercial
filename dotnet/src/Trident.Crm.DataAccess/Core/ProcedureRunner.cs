using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace Trident.Crm.DataAccess.Core;

/// <summary>Small helpers shared by repositories: execute, read cursors, translate Oracle errors.</summary>
public abstract class RepositoryBase(IDbSession session)
{
    protected IDbSession Session { get; } = session;

    protected async Task ExecuteAsync(OracleCommand cmd, CancellationToken ct)
    {
        try
        {
            await cmd.ExecuteNonQueryAsync(ct);
        }
        catch (OracleException ex)
        {
            throw CrmDataException.From(ex);
        }
    }

    protected static async Task<List<T>> ReadCursorAsync<T>(OracleParameter cursorParam, CancellationToken ct) where T : new()
    {
        if (cursorParam.Value is not OracleRefCursor rc || rc.IsNull) return [];
        await using var reader = rc.GetDataReader();
        return await RowMapper.ReadAllAsync<T>(reader, ct);
    }

    /// <summary>Run a procedure that has one OUT REF CURSOR named p_cur and map its rows.</summary>
    protected async Task<List<T>> QueryAsync<T>(string procedure, Action<OracleCommand> bind, CancellationToken ct) where T : new()
    {
        await using var cmd = await Session.CreateProcedureAsync(procedure, ct);
        bind(cmd);
        var cur = cmd.Cursor("p_cur");
        await ExecuteAsync(cmd, ct);
        return await ReadCursorAsync<T>(cur, ct);
    }
}
