using System.Data;
using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;

namespace Trident.Crm.DataAccess.Core;

/// <summary>
/// One Oracle connection per request (scoped). Repositories share it, so the business layer can run several
/// procedure calls inside one transaction with <see cref="BeginTransactionAsync"/>.
/// </summary>
public interface IDbSession : IAsyncDisposable
{
    Task<OracleCommand> CreateProcedureAsync(string procedureName, CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
    bool InTransaction { get; }
    /// <summary>Sets the time zone LOCALTIMESTAMP and CURRENT_DATE use in the procedures. Call it through IEntityClock.</summary>
    Task UseTimeZoneAsync(string timeZone, CancellationToken ct = default);
}

public sealed class OracleDbSession(IOptions<OracleOptions> options) : IDbSession
{
    private readonly OracleOptions _options = options.Value;
    private OracleConnection? _connection;
    private OracleTransaction? _transaction;

    private string _timeZone = options.Value.DefaultTimeZone;

    public bool InTransaction => _transaction is not null;

    public async Task UseTimeZoneAsync(string timeZone, CancellationToken ct = default)
    {
        if (_timeZone == timeZone) return;
        _timeZone = timeZone;
        if (_connection is not null) await ApplyTimeZoneAsync(_connection, ct);
    }

    private async Task ApplyTimeZoneAsync(OracleConnection connection, CancellationToken ct)
    {
        if (!TimeZones.IsValid(_timeZone)) throw new ArgumentException($"'{_timeZone}' is not a time zone.");
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"ALTER SESSION SET TIME_ZONE = '{_timeZone}'"; // takes no bind variable; IsValid allows no quotes
        await cmd.ExecuteNonQueryAsync(ct);
    }

    private async Task<OracleConnection> ConnectionAsync(CancellationToken ct)
    {
        if (_connection is null)
        {
            var connection = new OracleConnection(_options.ConnectionString);
            try
            {
                await connection.OpenAsync(ct);
                await ApplyTimeZoneAsync(connection, ct); // always: a pooled connection still has the zone of its last request
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
            _connection = connection;
        }
        return _connection;
    }

    public async Task<OracleCommand> CreateProcedureAsync(string procedureName, CancellationToken ct = default)
    {
        var conn = await ConnectionAsync(ct);
        var cmd = conn.CreateCommand();
        cmd.CommandText = procedureName;
        cmd.CommandType = CommandType.StoredProcedure;
        cmd.BindByName = true;
        cmd.CommandTimeout = _options.CommandTimeoutSeconds;
        cmd.InitialLOBFetchSize = -1; // read CLOBs inline as strings
        if (_transaction is not null) cmd.Transaction = _transaction;
        return cmd;
    }

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is not null) throw new InvalidOperationException("A transaction is already open.");
        var conn = await ConnectionAsync(ct);
        _transaction = (OracleTransaction)await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction is null) return;
        await _transaction.CommitAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is null) return;
        await _transaction.RollbackAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async ValueTask DisposeAsync()
    {
        if (_transaction is not null) await _transaction.RollbackAsync();
        if (_connection is not null) await _connection.DisposeAsync();
    }
}
