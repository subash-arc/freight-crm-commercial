using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>Approvals handed to somebody else for a period, for example during leave. An administrator can do it for anyone.</summary>
public sealed class DelegationService(IDbSession db, ICurrentUserAccessor currentUser, ICrudRepository<ApprovalDelegation> delegations, ApproverDirectoryLoader directory, IEntityClock clock)
{
    /// <summary>Active delegations in the chosen legal entity that the user gave or received; all of them for an administrator.</summary>
    public async Task<List<ApprovalDelegation>> ListAsync(CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        return (await delegations.ListAsync(activeOnly: true, ct: ct))
            .Where(d => user.IsHere(d.LegalEntityId))
            .Where(d => d.ValidTo is null || d.ValidTo >= clock.Today)
            .Where(d => user.IsAdmin || d.FromUserId == user.UserId || d.ToUserId == user.UserId).ToList();
    }

    public async Task<List<DelegationOption>> OptionsAsync(long? fromUserId, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        return (await directory.LoadAsync(ct)).OptionsFor(ActingFor(user, fromUserId)).Where(o => user.IsHere(o.LegalEntityId)).ToList();
    }

    public async Task<ApprovalDelegation> CreateAsync(CreateDelegationRequest req, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        var from = ActingFor(user, req.FromUserId);
        if (req.ValidTo is { } to && (to.Date < req.ValidFrom.Date || to.Date < clock.Today))
            throw new BusinessRuleException("The end date must be today or later, and not before the start date.");
        var option = (await directory.LoadAsync(ct)).OptionsFor(from)
            .FirstOrDefault(o => user.IsHere(o.LegalEntityId) && o.LegalEntityId == req.LegalEntityId && o.RoleId == req.RoleId && o.DepartmentId == req.DepartmentId);
        if (option is null || option.Candidates.All(c => c.UserId != req.ToUserId))
            throw new ForbiddenException("These approvals cannot be delegated to this person.");
        return await db.InTransactionAsync(() => delegations.SaveAsync(new ApprovalDelegation
        {
            LegalEntityId = req.LegalEntityId, FromUserId = from, ToUserId = req.ToUserId, RoleId = req.RoleId, DepartmentId = req.DepartmentId,
            ValidFrom = req.ValidFrom.Date, ValidTo = req.ValidTo?.Date, Reason = req.Reason
        }, user.UserId, ct), ct);
    }

    public async Task EndAsync(long id, int rowVersion, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        await db.InTransactionAsync(async () =>
        {
            var d = await delegations.GetAsync(id, ct) ?? throw new NotFoundException("Delegation not found.");
            if (!user.IsHere(d.LegalEntityId)) throw new ForbiddenException("This delegation belongs to another legal entity.");
            if (d.FromUserId != user.UserId && !user.IsAdmin) throw new ForbiddenException("Only the person who delegated can end this.");
            d.IsActive = false;
            d.RowVersion = rowVersion;
            await delegations.SaveAsync(d, user.UserId, ct);
        }, ct);
    }

    private static long ActingFor(CurrentUser user, long? fromUserId) =>
        fromUserId is null || fromUserId == user.UserId ? user.UserId
            : user.IsAdmin ? fromUserId.Value : throw new ForbiddenException("Only an administrator can delegate for somebody else.");
}
