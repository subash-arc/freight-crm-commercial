using Trident.Crm.Business.Approval;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>Loads what <see cref="ApproverDirectory"/> needs.</summary>
public sealed class ApproverDirectoryLoader(IApprovalRepository approvals, ICrudRepository<ApprovalDelegation> delegations, ReferenceData refData, IEntityClock clock)
{
    public async Task<ApproverDirectory> LoadAsync(CancellationToken ct = default) => new(
        await refData.AllAsync<Role>(ct),
        await approvals.ListApproverRolesAsync(ct),
        await approvals.ListDepartmentMembersAsync(ct),
        await delegations.ListAsync(activeOnly: true, ct: ct),
        await refData.AllAsync<DelegationRule>(ct),
        await refData.AllAsync<ApprovalRule>(ct),
        clock.Today);
}
