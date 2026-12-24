using Microsoft.Extensions.Options;

namespace Trident.Crm.DataAccess.Core;

/// <summary>
/// The time of the legal entity the request works in. Every time the CRM records, and every "today" it compares a date with,
/// comes from here or from the Oracle session, which <see cref="UseAsync"/> puts on the same time zone. Times are stored and
/// returned as the entity's own wall-clock time, so do not use DateTime.Now, UtcNow or Today in the business layer.
/// </summary>
public interface IEntityClock
{
    string TimeZone { get; }
    DateTime Now { get; }
    DateTime Today { get; }
    /// <summary>The same moment with its offset, for messages to other systems.</summary>
    DateTimeOffset NowWithOffset { get; }
    Task UseAsync(string timeZone, CancellationToken ct = default);
}

public sealed class EntityClock(IDbSession db, IOptions<OracleOptions> options, TimeProvider time) : IEntityClock
{
    private TimeZoneInfo _zone = TimeZones.Find(options.Value.DefaultTimeZone);

    public string TimeZone => _zone.Id;
    public DateTimeOffset NowWithOffset => TimeZoneInfo.ConvertTime(time.GetUtcNow(), _zone);
    public DateTime Now => NowWithOffset.DateTime;
    public DateTime Today => Now.Date;

    public async Task UseAsync(string timeZone, CancellationToken ct = default)
    {
        _zone = TimeZones.Find(timeZone);
        await db.UseTimeZoneAsync(timeZone, ct);
    }
}

public static class TimeZones
{
    /// <summary>Region names such as Asia/Riyadh, which .NET and Oracle both know. Windows names and offsets are refused.</summary>
    public static bool IsValid(string? name) =>
        name is not null && name.Contains('/') && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '_' or '-' or '+')
        && TimeZoneInfo.TryFindSystemTimeZoneById(name, out _);

    public static TimeZoneInfo Find(string name) =>
        IsValid(name) ? TimeZoneInfo.FindSystemTimeZoneById(name) : throw new ArgumentException($"'{name}' is not a time zone. Use a name such as Asia/Dubai.");
}
