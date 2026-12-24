using Trident.Crm.Models.Common;

namespace Trident.Crm.Business.Common;

/// <summary>Supplies the signed-in user; implemented in the API from the authenticated principal.</summary>
public interface ICurrentUserAccessor
{
    /// <summary>The user in the legal entity they chose; also puts the clock on that entity's time.</summary>
    Task<CurrentUser> GetAsync(CancellationToken ct = default);
    /// <summary>The legal entities the user has a role in, to choose from when signing in.</summary>
    Task<List<EntityChoice>> ListEntitiesAsync(CancellationToken ct = default);
}
