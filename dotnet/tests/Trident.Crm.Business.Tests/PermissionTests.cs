using Trident.Crm.Business.Common;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Business.Tests;

public class PermissionTests
{
    private const long Uae = 1, Ksa = 2;
    private const long Gm = 1, Hod = 2, Manager = 3, Exec = 4, Other = 5;

    private static readonly AppUser[] Users =
    [
        new() { AppUserId = Gm }, new() { AppUserId = Hod, LineManagerId = Gm }, new() { AppUserId = Manager, LineManagerId = Hod },
        new() { AppUserId = Exec, LineManagerId = Manager }, new() { AppUserId = Other, LineManagerId = Hod }
    ];

    private static PermissionGrant Grant(string function, string ticks, long entity = Uae) =>
        new(function, entity, ticks.Contains('V'), ticks.Contains('C'), ticks.Contains('E'), ticks.Contains('A'));

    private static CurrentUser User(long id, params PermissionGrant[] grants) => new() { UserId = id, LegalEntityId = Uae, Permissions = grants };

    private static void Try(CurrentUser u, long owner, string function, PermissionAction action, long entity = Uae) =>
        QuotePermissions.Require(u, new QuoteHeader { LegalEntityId = entity, OwnerUserId = owner }, QuotePermissions.TeamOf(u.UserId, Users), function, action);

    [Fact]
    public void Without_a_permission_nothing_is_allowed()
    {
        var u = User(Exec);
        Assert.False(u.Can(AppFunctions.Quote, PermissionAction.View));
        Assert.Throws<ForbiddenException>(() => Try(u, Exec, AppFunctions.Quote, PermissionAction.View));
    }

    [Fact]
    public void A_permission_counts_only_in_its_own_company()
    {
        var u = User(Exec, Grant(AppFunctions.Quote, "VCE"));
        Try(u, Exec, AppFunctions.Quote, PermissionAction.Edit);
        var ex = Assert.Throws<ForbiddenException>(() => Try(u, Exec, AppFunctions.Quote, PermissionAction.Edit, Ksa));
        Assert.Contains("another legal entity", ex.Message);
    }

    [Fact]
    public void Quotes_of_other_people_need_the_second_permission()
    {
        var u = User(Exec, Grant(AppFunctions.Quote, "VCE"), Grant(AppFunctions.QuoteSend, "E"));
        Assert.Throws<ForbiddenException>(() => Try(u, Other, AppFunctions.Quote, PermissionAction.View));
        Assert.Throws<ForbiddenException>(() => Try(u, Other, AppFunctions.QuoteSend, PermissionAction.Edit));

        var reader = User(Exec, Grant(AppFunctions.Quote, "VCE"), Grant(AppFunctions.QuoteAll, "V"));
        Try(reader, Other, AppFunctions.Quote, PermissionAction.View);
        Assert.Throws<ForbiddenException>(() => Try(reader, Other, AppFunctions.Quote, PermissionAction.Edit));
    }

    [Fact]
    public void A_line_manager_works_on_the_quotes_of_the_people_below()
    {
        Try(User(Hod, Grant(AppFunctions.Quote, "VCE")), Exec, AppFunctions.Quote, PermissionAction.Edit);
        Assert.Throws<ForbiddenException>(() => Try(User(Manager, Grant(AppFunctions.Quote, "VCE")), Other, AppFunctions.Quote, PermissionAction.Edit));
    }

    [Fact]
    public void An_approver_can_open_any_quote_of_the_company_but_not_change_it()
    {
        var u = User(Manager, Grant(AppFunctions.QuoteApproval, "A"));
        Try(u, Other, AppFunctions.Quote, PermissionAction.View);
        Assert.Throws<ForbiddenException>(() => Try(u, Other, AppFunctions.Quote, PermissionAction.Edit));
    }

    [Fact]
    public void An_administrator_may_do_everything_except_approve()
    {
        var u = new CurrentUser { UserId = 9, LegalEntityId = Uae, Roles = [new UserRoleGrant(1, RoleCodes.Admin, 0, false, true, Uae)] };
        Try(u, Exec, AppFunctions.Quote, PermissionAction.Edit);
        Assert.False(u.Can(AppFunctions.QuoteApproval, PermissionAction.Approve));
    }

    [Fact]
    public void Nobody_works_on_another_entity_than_the_one_chosen_at_sign_in()
    {
        var admin = new CurrentUser { UserId = 9, LegalEntityId = Uae, EntityCode = "UAE", Roles = [new UserRoleGrant(1, RoleCodes.Admin, 0, false, true, Uae)] };
        var ex = Assert.Throws<ForbiddenException>(() => Try(admin, Exec, AppFunctions.Quote, PermissionAction.View, Ksa));
        Assert.Contains("Switch legal entity", ex.Message);
        Assert.True(admin.Can(AppFunctions.MasterData, PermissionAction.Edit)); // shared master data has no entity
    }

    [Fact]
    public void Approval_goes_to_the_line_manager_or_the_next_one_up_who_may_approve()
    {
        Assert.Equal(Manager, QuotePermissions.ApproverAbove(Exec, Users, new HashSet<long> { Manager, Hod, Gm }, new HashSet<long> { Exec }));
        Assert.Equal(Hod, QuotePermissions.ApproverAbove(Exec, Users, new HashSet<long> { Hod, Gm }, new HashSet<long> { Exec }));
        // the manager owns the quote, so the head of department signs off
        Assert.Equal(Hod, QuotePermissions.ApproverAbove(Exec, Users, new HashSet<long> { Manager, Hod, Gm }, new HashSet<long> { Manager }));
        Assert.Null(QuotePermissions.ApproverAbove(Gm, Users, new HashSet<long> { Gm }, new HashSet<long>()));
    }

    [Fact]
    public void A_loop_of_line_managers_does_not_hang()
    {
        AppUser[] loop = [new() { AppUserId = 1, LineManagerId = 2 }, new() { AppUserId = 2, LineManagerId = 1 }];
        Assert.Null(QuotePermissions.ApproverAbove(1, loop, new HashSet<long>(), new HashSet<long>()));
        Assert.Equal(2, QuotePermissions.TeamOf(1, loop).Count);
    }

    private static QuoteCharge Charge(decimal? buy = 100, long code = 1) => new()
    {
        QuoteChargeId = 7, ChargeCodeId = code, BuyRate = buy, BuyCurrencyId = buy is null ? null : 10, VendorId = buy is null ? null : 3,
        BuySource = buy is null ? null : "MANUAL", BuyAmount = buy, SellRate = 150
    };

    [Fact]
    public void Saving_a_charge_without_seeing_the_cost_keeps_the_stored_cost()
    {
        var sent = Charge(buy: null);
        QuotePermissions.ProtectCost(sent, Charge(), canView: false, canEdit: false);
        Assert.Equal(100, sent.BuyRate);
        Assert.Equal(10, sent.BuyCurrencyId);
        Assert.Equal(3, sent.VendorId);
        Assert.Equal("MANUAL", sent.BuySource);
        Assert.Equal(100, sent.BuyAmount);
    }

    [Fact]
    public void A_cost_does_not_move_to_another_charge_code_or_a_new_line()
    {
        var changed = Charge(buy: null, code: 2);
        QuotePermissions.ProtectCost(changed, Charge(), canView: false, canEdit: false);
        Assert.Null(changed.BuyRate);
        var added = Charge(buy: 5);
        QuotePermissions.ProtectCost(added, null, canView: false, canEdit: false);
        Assert.Null(added.BuyRate);
    }

    [Fact]
    public void Someone_who_only_sees_the_cost_cannot_change_it()
    {
        QuotePermissions.ProtectCost(Charge(), Charge(), canView: true, canEdit: false);
        QuotePermissions.ProtectCost(Charge(buy: null), null, canView: true, canEdit: false);
        Assert.Throws<ForbiddenException>(() => QuotePermissions.ProtectCost(Charge(buy: 90), Charge(), canView: true, canEdit: false));
    }

    [Fact]
    public void Permission_ticks_are_limited_to_the_function_and_include_view()
    {
        var quote = new AppFunction { HasView = true, HasCreate = true, HasEdit = true };
        var p = PermissionService.Fit(new RolePermission { CanEdit = true, CanApprove = true }, quote);
        Assert.True(p.CanView);
        Assert.True(p.CanEdit);
        Assert.False(p.CanApprove);
        Assert.False(PermissionService.Fit(new RolePermission { CanEdit = true }, new AppFunction { HasEdit = true }).CanView);
    }
}
