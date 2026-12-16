using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;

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

    /// <summary>Header status once a version has been sent: first version is QUOTED, any later one NEGOTIATING.</summary>
    public static string HeaderStatusAfterSend(int versionNo) => versionNo <= 1 ? HeaderStatus.Quoted : HeaderStatus.Negotiating;
}
