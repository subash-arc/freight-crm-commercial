using Trident.Crm.DataAccess.Core;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Security;

namespace Trident.Crm.DataAccess.Repositories;

/// <summary>Department and approver procedures beyond plain CRUD (CRM_APPROVAL_PKG).</summary>
public interface IApprovalRepository
{
    Task<List<ApproverRole>> ListApproverRolesAsync(CancellationToken ct = default);
    /// <summary>The services of every department.</summary>
    Task<List<DepartmentService>> ListDepartmentServicesAsync(CancellationToken ct = default);
    /// <summary>The approvers of every department.</summary>
    Task<List<DepartmentMember>> ListDepartmentMembersAsync(CancellationToken ct = default);
    /// <summary>Holds the version until the transaction ends, so approvals of one quote are decided one after the other.</summary>
    Task LockVersionAsync(long versionId, CancellationToken ct = default);
}

public sealed class ApprovalRepository(IDbSession session) : RepositoryBase(session), IApprovalRepository
{
    private const string Pkg = "CRM_APPROVAL_PKG.";

    public Task<List<ApproverRole>> ListApproverRolesAsync(CancellationToken ct = default) =>
        QueryAsync<ApproverRole>(Pkg + "LIST_APPROVER_ROLES", _ => { }, ct);

    public Task<List<DepartmentService>> ListDepartmentServicesAsync(CancellationToken ct = default) =>
        QueryAsync<DepartmentService>(Pkg + "LIST_DEPARTMENT_SERVICE", c => c.In("p_department_id", null), ct);

    public Task<List<DepartmentMember>> ListDepartmentMembersAsync(CancellationToken ct = default) =>
        QueryAsync<DepartmentMember>(Pkg + "LIST_DEPARTMENT_MEMBER", c => c.In("p_department_id", null), ct);

    public async Task LockVersionAsync(long versionId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "LOCK_QUOTE_VERSION", ct);
        cmd.In("p_quote_version_id", versionId);
        await ExecuteAsync(cmd, ct);
    }
}
