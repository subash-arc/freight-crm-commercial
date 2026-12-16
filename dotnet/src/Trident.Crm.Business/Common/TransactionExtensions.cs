using Trident.Crm.DataAccess.Core;

namespace Trident.Crm.Business.Common;

public static class TransactionExtensions
{
    /// <summary>Run work in one database transaction; commits on success, rolls back on any exception.</summary>
    public static async Task<T> InTransactionAsync<T>(this IDbSession session, Func<Task<T>> work, CancellationToken ct = default)
    {
        if (session.InTransaction) return await work();
        await session.BeginTransactionAsync(ct);
        try
        {
            var result = await work();
            await session.CommitAsync(ct);
            return result;
        }
        catch
        {
            await session.RollbackAsync(ct);
            throw;
        }
    }

    public static Task InTransactionAsync(this IDbSession session, Func<Task> work, CancellationToken ct = default) =>
        session.InTransactionAsync(async () => { await work(); return true; }, ct);
}
