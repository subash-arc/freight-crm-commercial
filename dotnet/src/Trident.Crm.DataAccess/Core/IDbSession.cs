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
}

public sealed class OracleDbSession(IOptions<OracleOptions> options) : IDbSession
{
    private readonly OracleOptions _options = options.Value;
    private OracleConnection? _connection;
    private OracleTransaction? _transaction;

    public bool InTransaction => _transaction is not null;

    private async Task<OracleConnection> ConnectionAsync(CancellationToken ct)
    {
        if (_connection is null)
        {
            _connection = new OracleConnection(_options.ConnectionString);
            await _connection.OpenAsync(ct);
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
