using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;
using Trident.Crm.DataAccess.Core;
using Xunit;

namespace Trident.Crm.Business.Tests;

/// <summary>Each legal entity has its own time and its own "today".</summary>
public class EntityClockTests
{
    private sealed class At(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class Session : IDbSession
    {
        public string? Zone;
        public bool InTransaction => false;
        public Task UseTimeZoneAsync(string timeZone, CancellationToken ct = default) { Zone = timeZone; return Task.CompletedTask; }
        public Task<OracleCommand> CreateProcedureAsync(string procedureName, CancellationToken ct = default) => throw new NotSupportedException();
        public Task BeginTransactionAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task CommitAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task RollbackAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    // 24 December 20:30 UTC: already the 25th in Dubai, still the 24th in Riyadh
    private static readonly DateTimeOffset Moment = new(2026, 12, 24, 20, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Asia/Dubai", 25, 0, 4)]
    [InlineData("Asia/Riyadh", 24, 23, 3)]
    public async Task Time_and_today_follow_the_entity(string zone, int day, int hour, int offset)
    {
        var db = new Session();
        var clock = new EntityClock(db, Options.Create(new OracleOptions()), new At(Moment));
        await clock.UseAsync(zone);

        Assert.Equal(new DateTime(2026, 12, day, hour, 30, 0), clock.Now);
        Assert.Equal(new DateTime(2026, 12, day), clock.Today);
        Assert.Equal(TimeSpan.FromHours(offset), clock.NowWithOffset.Offset);
        Assert.Equal(zone, db.Zone); // the database session records in the same time
    }

    [Theory]
    [InlineData("Asia/Riyadh", true)]
    [InlineData("Asia/Atlantis", false)]
    [InlineData("Arabian Standard Time", false)] // Windows name: unknown to Oracle
    [InlineData("+04:00", false)]
    [InlineData("Asia/Dubai' --", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Accepts_only_region_names(string? zone, bool valid) => Assert.Equal(valid, TimeZones.IsValid(zone));
}
