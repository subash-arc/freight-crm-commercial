using Oracle.ManagedDataAccess.Client;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Security;

namespace Trident.Crm.DataAccess.Repositories;

public interface IMasterRepository
{
    Task<string> NextDocNoAsync(long legalEntityId, string docType, long userId, CancellationToken ct = default);
    Task<List<FxRate>> ListLatestFxRatesAsync(long toCurrencyId, DateTime asOf, CancellationToken ct = default);
    Task<List<MarginPolicy>> ListMarginPoliciesInForceAsync(long legalEntityId, DateTime asOf, CancellationToken ct = default);
    Task<(AppUser? User, List<UserRoleGrant> Roles)> GetUserByLoginAsync(string login, CancellationToken ct = default);
    /// <summary>What the login may do today, per function and legal entity, over all its roles.</summary>
    Task<List<PermissionGrant>> ListLoginPermissionsAsync(string login, CancellationToken ct = default);
    /// <summary>Active users whose role lets them approve quotations of the entity today.</summary>
    Task<HashSet<long>> ListQuoteApproversAsync(long legalEntityId, CancellationToken ct = default);
    /// <summary>The permissions of every role.</summary>
    Task<List<RolePermission>> ListRolePermissionsAsync(CancellationToken ct = default);
}

public sealed class MasterRepository(IDbSession session) : RepositoryBase(session), IMasterRepository
{
    public async Task<string> NextDocNoAsync(long legalEntityId, string docType, long userId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync("CRM_MASTER_PKG.NEXT_DOC_NO", ct);
        cmd.In("p_legal_entity_id", legalEntityId);
        cmd.In("p_doc_type", docType);
        cmd.In("p_user_id", userId);
        var no = cmd.Out("p_doc_no", OracleDbType.Varchar2, 60);
        await ExecuteAsync(cmd, ct);
        return no.AsString()!;
    }

    public Task<List<FxRate>> ListLatestFxRatesAsync(long toCurrencyId, DateTime asOf, CancellationToken ct = default) =>
        QueryAsync<FxRate>("CRM_MASTER_PKG.LIST_LATEST_FX_RATES", c =>
        {
            c.In("p_to_currency_id", toCurrencyId);
            c.In("p_as_of", asOf);
        }, ct);

    public Task<List<MarginPolicy>> ListMarginPoliciesInForceAsync(long legalEntityId, DateTime asOf, CancellationToken ct = default) =>
        QueryAsync<MarginPolicy>("CRM_MASTER_PKG.LIST_MARGIN_POLICIES_IN_FORCE", c =>
        {
            c.In("p_legal_entity_id", legalEntityId);
            c.In("p_as_of", asOf);
        }, ct);

    private sealed class RoleRow
    {
        public long RoleId { get; set; }
        public string RoleCode { get; set; } = "";
        public int RankNo { get; set; }
        public bool CanApprove { get; set; }
        public bool CanSeeBuyRates { get; set; }
        public long LegalEntityId { get; set; }
    }

    private sealed class PermissionRow
    {
        public string FunctionCode { get; set; } = "";
        public long LegalEntityId { get; set; }
        public bool CanView { get; set; }
        public bool CanCreate { get; set; }
        public bool CanEdit { get; set; }
        public bool CanApprove { get; set; }
    }

    private sealed class UserIdRow
    {
        public long AppUserId { get; set; }
    }

    public async Task<List<PermissionGrant>> ListLoginPermissionsAsync(string login, CancellationToken ct = default) =>
        (await QueryAsync<PermissionRow>("CRM_SECURITY_PKG.LIST_LOGIN_PERMISSIONS", c => c.In("p_login_name", login), ct))
            .Select(x => new PermissionGrant(x.FunctionCode, x.LegalEntityId, x.CanView, x.CanCreate, x.CanEdit, x.CanApprove)).ToList();

    public async Task<HashSet<long>> ListQuoteApproversAsync(long legalEntityId, CancellationToken ct = default) =>
        (await QueryAsync<UserIdRow>("CRM_SECURITY_PKG.LIST_QUOTE_APPROVERS", c => c.In("p_legal_entity_id", legalEntityId), ct))
            .Select(x => x.AppUserId).ToHashSet();

    public Task<List<RolePermission>> ListRolePermissionsAsync(CancellationToken ct = default) =>
        QueryAsync<RolePermission>("CRM_SECURITY_PKG.LIST_ROLE_PERMISSION", c => c.In("p_role_id", null), ct);

    public async Task<(AppUser? User, List<UserRoleGrant> Roles)> GetUserByLoginAsync(string login, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync("CRM_SECURITY_PKG.GET_USER_BY_LOGIN", ct);
        cmd.In("p_login_name", login);
        var u = cmd.Cursor("p_user_cur");
        var r = cmd.Cursor("p_roles_cur");
        await ExecuteAsync(cmd, ct);
        var user = (await ReadCursorAsync<AppUser>(u, ct)).FirstOrDefault();
        var roles = (await ReadCursorAsync<RoleRow>(r, ct))
            .Select(x => new UserRoleGrant(x.RoleId, x.RoleCode, x.RankNo, x.CanApprove, x.CanSeeBuyRates, x.LegalEntityId))
            .ToList();
        return (user, roles);
    }
}
