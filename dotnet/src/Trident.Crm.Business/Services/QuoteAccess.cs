using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Business.Services;

/// <summary>Loads what <see cref="QuotePermissions"/> needs and applies it. Every quote service call goes through here first.</summary>
public sealed class QuoteAccess(
    ICurrentUserAccessor currentUser,
    ICrudRepository<QuoteHeader> headers,
    ICrudRepository<QuoteVersion> versions,
    ReferenceData refData)
{
    public async Task<(CurrentUser User, QuoteHeader Header)> RequireAsync(long headerId, string function, PermissionAction action, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        var header = await headers.GetAsync(headerId, ct) ?? throw new NotFoundException($"Quote {headerId} was not found.");
        QuotePermissions.Require(user, header, await TeamAsync(user, ct), function, action);
        return (user, header);
    }

    public async Task<(CurrentUser User, QuoteHeader Header)> RequireForVersionAsync(long versionId, string function, PermissionAction action, CancellationToken ct = default)
    {
        var version = await versions.GetAsync(versionId, ct) ?? throw new NotFoundException($"Quote version {versionId} was not found.");
        return await RequireAsync(version.QuoteHeaderId, function, action, ct);
    }

    public async Task<HashSet<long>> TeamAsync(CurrentUser user, CancellationToken ct = default) =>
        QuotePermissions.TeamOf(user.UserId, await refData.AllAsync<AppUser>(ct));
}
