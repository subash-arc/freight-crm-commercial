using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Lifecycle;

/// <summary>
/// The version state machine agreed in the lifecycle design. The header status is derived from what happens to
/// versions (see QuoteService). The database separately refuses to unfreeze a SENT version.
/// </summary>
public static class QuoteLifecycle
{
    private static readonly Dictionary<string, string[]> Allowed = new()
    {
        [VersionStatus.Draft] = [VersionStatus.PendingApproval, VersionStatus.Released, VersionStatus.Withdrawn],
        [VersionStatus.PendingApproval] = [VersionStatus.Released, VersionStatus.Draft, VersionStatus.Withdrawn],
        [VersionStatus.Released] = [VersionStatus.Sent, VersionStatus.Draft, VersionStatus.Withdrawn],
        [VersionStatus.Sent] = [VersionStatus.Countered, VersionStatus.Accepted, VersionStatus.Declined, VersionStatus.Expired,
                                VersionStatus.Superseded, VersionStatus.Withdrawn],
        [VersionStatus.Countered] = [VersionStatus.Accepted, VersionStatus.Declined, VersionStatus.Expired,
                                     VersionStatus.Superseded, VersionStatus.Withdrawn],
        [VersionStatus.Superseded] = [],
        [VersionStatus.Accepted] = [],
        [VersionStatus.Declined] = [],
        [VersionStatus.Expired] = [],
        [VersionStatus.Withdrawn] = []
    };

    public static bool CanMove(string from, string to) => Allowed.TryGetValue(from, out var next) && next.Contains(to);

    public static void EnsureCanMove(string from, string to)
    {
        if (!CanMove(from, to))
            throw new BusinessRuleException($"A {Label(from)} version cannot be moved to {Label(to)}.");
    }

    public static string Label(string status) => status.Replace('_', ' ').ToLowerInvariant();

    /// <summary>Any version that left the house can be the start of a new one: also an older one, an expired one or one that was taken back.</summary>
    public static bool CanRevise(string status) => status != VersionStatus.Accepted && !VersionStatus.Internal.Contains(status);

    /// <summary>A sent quote is QUOTED, and stays NEGOTIATING once the customer countered or a live offer was revised.</summary>
    public static string HeaderStatusAfterSend(string current) =>
        current == HeaderStatus.Negotiating ? HeaderStatus.Negotiating : HeaderStatus.Quoted;

    /// <summary>
    /// What the quote falls back to when a version that was never sent is discarded: the offer still with the customer, else the
    /// one that expired. Null when there is neither, because the quote would be left without anything.
    /// </summary>
    public static (QuoteVersion Version, string HeaderStatus)? AfterDiscard(IEnumerable<QuoteVersion> others)
    {
        var all = others.ToList();
        if (all.FirstOrDefault(v => VersionStatus.Live.Contains(v.VersionStatus)) is { } live)
            return (live, live.VersionStatus == VersionStatus.Countered || all.Any(v => v.VersionStatus == VersionStatus.Superseded)
                ? HeaderStatus.Negotiating : HeaderStatus.Quoted);
        return all.Where(v => v.VersionStatus == VersionStatus.Expired).MaxBy(v => v.VersionNo) is { } expired ? (expired, HeaderStatus.Expired) : null;
    }

    public const int ReopenDays = 90;

    /// <summary>Last day on which a lost or cancelled quote can be reopened; null for any other status.</summary>
    public static DateTime? ReopenUntil(string headerStatus, IEnumerable<QuoteStatusHistory> history) =>
        headerStatus is not (HeaderStatus.Lost or HeaderStatus.Cancelled) ? null
            : history.Where(h => h.StatusLevel == "HEADER" && h.ToStatus == headerStatus).Max(h => (DateTime?)h.ChangedAt)?.Date.AddDays(ReopenDays);
}
