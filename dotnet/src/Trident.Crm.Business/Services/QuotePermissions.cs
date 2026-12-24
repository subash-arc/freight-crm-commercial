using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Business.Services;

/// <summary>Who may do what with a quote. No database access, so every rule here can be unit tested.</summary>
public static class QuotePermissions
{
    /// <summary>The user and everyone who reports to them, directly or through others.</summary>
    public static HashSet<long> TeamOf(long userId, IEnumerable<AppUser> users)
    {
        var reports = users.Where(u => u.LineManagerId is not null).ToLookup(u => u.LineManagerId!.Value, u => u.AppUserId!.Value);
        var team = new HashSet<long> { userId };
        var open = new Queue<long>(team);
        while (open.TryDequeue(out var id))
            foreach (var report in reports[id])
                if (team.Add(report)) open.Enqueue(report);
        return team;
    }

    /// <summary>
    /// The first person up the line of authority who may approve, starting at the user's line manager. People in
    /// <paramref name="barred"/> (the quote's own preparers) are passed over. Null when nobody above can approve.
    /// </summary>
    public static long? ApproverAbove(long userId, IEnumerable<AppUser> users, IReadOnlySet<long> approvers, IReadOnlySet<long> barred)
    {
        var managers = users.ToDictionary(u => u.AppUserId!.Value, u => u.LineManagerId);
        var seen = new HashSet<long> { userId };
        var next = managers.GetValueOrDefault(userId);
        while (next is { } id && seen.Add(id))
        {
            if (approvers.Contains(id) && !barred.Contains(id)) return id;
            next = managers.GetValueOrDefault(id);
        }
        return null;
    }

    /// <summary>Stops unless the user may use the function on this quote: first the role, then whose quote it is.</summary>
    public static void Require(CurrentUser user, QuoteHeader quote, IReadOnlySet<long> team, string function, PermissionAction action)
    {
        var entity = quote.LegalEntityId;
        // an approver has to be able to open what they are asked to approve
        if (action == PermissionAction.View && user.Can(AppFunctions.QuoteApproval, PermissionAction.Approve, entity)) return;
        user.Require(function, action, entity);
        if (team.Contains(quote.OwnerUserId)) return;
        user.Require(AppFunctions.QuoteAll, action == PermissionAction.View ? PermissionAction.View : PermissionAction.Edit, entity);
    }

    /// <summary>The same checks as a list of answers, so the screens can leave out what would be refused.</summary>
    public static QuoteRights RightsOn(CurrentUser user, QuoteHeader quote, IReadOnlySet<long> team)
    {
        var entity = quote.LegalEntityId;
        var mayChange = team.Contains(quote.OwnerUserId) || user.Can(AppFunctions.QuoteAll, PermissionAction.Edit, entity);
        bool May(string function) => mayChange && user.Can(function, PermissionAction.Edit, entity);
        return new QuoteRights(May(AppFunctions.Quote), May(AppFunctions.QuoteSend), May(AppFunctions.QuoteAnswer), May(AppFunctions.QuoteClose),
            May(AppFunctions.QuoteReopen), May(AppFunctions.QuoteHandover), user.Can(AppFunctions.QuoteCost, PermissionAction.View, entity), user.Can(AppFunctions.QuoteCost, PermissionAction.Edit, entity));
    }

    /// <summary>Removes buy rates, vendors and margin for a user who may not see them.</summary>
    public static void HideCost(QuoteVersionBundle b)
    {
        foreach (var c in b.Charges) HideCost(c);
        foreach (var l in b.Legs) HideCost(l);
        foreach (var o in b.Options) HideCost(o);
        foreach (var a in b.Approvals) HideCost(a);
        HideCost(b.Version);
    }

    public static void HideCost(object part)
    {
        switch (part)
        {
            case QuoteCharge c:
                c.BuyRate = c.BuyAmount = c.BuyAmountBase = c.BuyMinAmount = c.MarginBase = null;
                c.BuyCurrencyId = c.VendorId = null;
                c.BuySource = c.BuySourceRef = null;
                break;
            case QuoteLeg l:
                l.LegBuyBase = null;
                break;
            case QuoteOption o:
                o.TotalBuyBase = o.MarginBase = o.MarginPct = null;
                break;
            case QuoteApproval a:
                a.ScopeMarginBase = null;
                break;
            case QuoteVersion v:
                v.TotalBuyBase = v.MarginBase = v.MarginPct = null;
                break;
        }
    }

    /// <summary>
    /// Keeps the stored cost when the user may not change it. Someone who cannot see it sends it back empty, so the stored
    /// values are put back; someone who can see it is told when they tried to change it. <paramref name="stored"/> is null
    /// for a new row.
    /// </summary>
    public static void ProtectCost(object part, object? stored, bool canView, bool canEdit)
    {
        switch (part)
        {
            case QuoteCharge c:
                if (canView && canEdit) return;
                var old = stored as QuoteCharge;
                if (canView)
                {
                    if (BuySide(c) != (old is null ? default : BuySide(old)))
                        throw new ForbiddenException("Your role does not let you change buy rates. Ask your administrator if you need it.");
                    return;
                }
                // a cost belongs to the charge it was entered for
                if (old?.ChargeCodeId != c.ChargeCodeId) old = null;
                (c.BuyRate, c.BuyCurrencyId, c.BuyMinAmount, c.VendorId, c.BuySource, c.BuySourceRef) = old is null ? default : BuySide(old);
                (c.BuyAmount, c.BuyAmountBase, c.MarginBase) = (old?.BuyAmount, old?.BuyAmountBase, old?.MarginBase);
                break;
            case QuoteLeg l when !canView:
                l.LegBuyBase = (stored as QuoteLeg)?.LegBuyBase;
                break;
            case QuoteOption o when !canView:
                var was = stored as QuoteOption;
                (o.TotalBuyBase, o.MarginBase, o.MarginPct) = (was?.TotalBuyBase, was?.MarginBase, was?.MarginPct);
                break;
        }
    }

    private static (decimal?, long?, decimal?, long?, string?, string?) BuySide(QuoteCharge c) =>
        (c.BuyRate, c.BuyCurrencyId, c.BuyMinAmount, c.VendorId, c.BuySource, c.BuySourceRef);
}
