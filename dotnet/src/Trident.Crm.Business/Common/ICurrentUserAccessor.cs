using Trident.Crm.Models.Common;

namespace Trident.Crm.Business.Common;

/// <summary>Supplies the signed-in user; implemented in the API from the authenticated principal.</summary>
public interface ICurrentUserAccessor
{
    Task<CurrentUser> GetAsync(CancellationToken ct = default);
}
