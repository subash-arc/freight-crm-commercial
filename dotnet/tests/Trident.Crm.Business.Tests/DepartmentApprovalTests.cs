using Trident.Crm.Business.Approval;
using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Security;

namespace Trident.Crm.Business.Tests;

public class DepartmentRoutingTests
{
    private const long Uae = 1, Freight = 1, Ecommerce = 2;
    private const long Fcl = 1, Customs = 2, Courier = 3, Documents = 4;
    private const long SeaDept = 10, CustomsDept = 11, AirDept = 12, EcomDept = 13, LinerDept = 14;

    private static readonly Department[] Departments = new[] { SeaDept, CustomsDept, AirDept, EcomDept, LinerDept }
        .Select(id => new Department { DepartmentId = id, DepartmentName = $"D{id}", SortNo = (int)id }).ToArray();

    private static readonly DepartmentService[] Services =
    [
        new() { DepartmentId = SeaDept, ServiceTypeId = Fcl }, new() { DepartmentId = CustomsDept, ServiceTypeId = Customs },
        new() { DepartmentId = AirDept, ServiceTypeId = Courier }, new() { DepartmentId = EcomDept, ServiceTypeId = Courier, QuotationTypeId = Ecommerce }
    ];

    private static readonly Dictionary<long, string> Names = new() { [Fcl] = "FCL", [Customs] = "Customs", [Courier] = "Courier", [Documents] = "Documents" };

    private static QuoteLeg Leg(long id, long service, long option = 1, long? parent = null, long? department = null) =>
        new() { QuoteLegId = id, SeqNo = (int)id, ServiceTypeId = service, QuoteOptionId = option, ParentLegId = parent, DepartmentId = department };

    private static QuoteCharge Charge(long leg, decimal sell, decimal margin, bool passThrough = false) =>
        new() { QuoteLegId = leg, SellAmountBase = sell, MarginBase = margin, ChargeStatus = "INCLUDED", IsPassThrough = passThrough };

    private static List<DepartmentShare> Split(QuoteLeg[] legs, QuoteCharge[]? charges = null, long type = Freight) =>
        DepartmentRouting.Split(new QuoteVersionBundle { Version = new QuoteVersion(), Legs = [.. legs], Charges = [.. charges ?? []] },
            1, Uae, type, Departments, Services, Names);

    [Fact]
    public void Each_department_gets_its_own_services_and_margin()
    {
        var shares = Split([Leg(1, Fcl), Leg(2, Customs)], [Charge(1, 1000, 100), Charge(2, 200, 10), Charge(2, 500, 0, passThrough: true)]);
        Assert.Equal([(SeaDept, "1. FCL", 1000m, 100m), (CustomsDept, "2. Customs", 200m, 10m)],
            shares.Select(s => (s.DepartmentId, s.ScopeText, s.SellBase, s.MarginBase)));
    }

    [Fact]
    public void The_quotation_type_can_send_a_service_to_another_department()
    {
        Assert.Equal(AirDept, Split([Leg(1, Courier)]).Single().DepartmentId);
        Assert.Equal(EcomDept, Split([Leg(1, Courier)], type: Ecommerce).Single().DepartmentId);
    }

    [Fact]
    public void A_department_chosen_on_the_service_wins() =>
        Assert.Equal(LinerDept, Split([Leg(1, Fcl, department: LinerDept)]).Single().DepartmentId);

    [Fact]
    public void A_service_without_a_department_follows_the_leg_it_serves_or_the_first_leg()
    {
        Assert.Equal("1. FCL, 3. Documents", Split([Leg(1, Fcl), Leg(2, Customs), Leg(3, Documents)])[0].ScopeText);
        Assert.Equal("2. Customs, 3. Documents", Split([Leg(1, Fcl), Leg(2, Customs), Leg(3, Documents, parent: 2)])[1].ScopeText);
        Assert.Throws<BusinessRuleException>(() => Split([Leg(1, Documents)]));
    }

    [Fact]
    public void Departments_of_every_option_are_asked_and_each_option_is_judged_by_itself()
    {
        var shares = Split([Leg(1, Fcl), Leg(2, Fcl, option: 2), Leg(3, Courier, option: 2)], [Charge(1, 1000, 100), Charge(2, 1000, -10), Charge(3, 300, 30)]);
        Assert.Equal([10m, -1m], shares[0].Activities.Select(a => a.MarginPct));
        Assert.Equal(1000m, shares[0].SellBase);          // the priced option
        Assert.Equal(300m, shares[1].SellBase);           // only in option B
    }
}

public class ApproverDirectoryTests
{
    private const long Uae = 1, Ksa = 2, Air = 10, Sea = 11;
    private const long Manager = 3, Hod = 4, Gm = 5;
    private const long AirMgr = 101, AirMgr2 = 102, AirHod = 103, SeaMgr = 104, SeaHod = 105, TheGm = 106, Exec = 107;
    private static readonly DateTime Today = new(2026, 12, 24);
    private static readonly HashSet<long> ByExec = [Exec];

    private static readonly Role[] Roles =
        [new() { RoleId = Manager, RoleName = "Manager", RankNo = 3 }, new() { RoleId = Hod, RoleName = "HOD", RankNo = 4 }, new() { RoleId = Gm, RoleName = "GM", RankNo = 5 }];

    private static ApproverRole Approver(long user, long role) => new() { AppUserId = user, FullName = $"U{user}", LegalEntityId = Uae, RoleId = role, RankNo = (int)role };
    private static DepartmentMember Member(long dept, long user, long role) => new() { DepartmentId = dept, LegalEntityId = Uae, AppUserId = user, RoleId = role };

    private static readonly DepartmentMember[] Staff =
        [Member(Air, AirMgr, Manager), Member(Air, AirMgr2, Manager), Member(Air, AirHod, Hod), Member(Sea, SeaMgr, Manager), Member(Sea, SeaHod, Hod)];

    private static readonly ApprovalRule[] Rules =
    [
        new() { ApprovalRuleId = 1, ConditionType = "ALWAYS", ApproverType = "DEPARTMENT", RequiredRoleId = Manager, StepNo = 1 },
        new() { ApprovalRuleId = 2, ConditionType = "ALWAYS", ApproverType = "DEPARTMENT", RequiredRoleId = Hod, StepNo = 2 },
        new() { ApprovalRuleId = 3, ConditionType = "MARGIN_BELOW_TARGET", ApproverType = "ROLE", RequiredRoleId = Gm, StepNo = 3 }
    ];

    private static readonly DelegationRule[] Allowed =
    [
        new() { FromRoleId = Manager, ToRoleId = Manager, SameDepartment = false }, new() { FromRoleId = Hod, ToRoleId = Manager, SameDepartment = true },
        new() { FromRoleId = Hod, ToRoleId = Hod, SameDepartment = false }
    ];

    private static ApproverDirectory Directory(DepartmentMember[]? staff = null, ApprovalDelegation[]? delegations = null, DelegationRule[]? allowed = null) =>
        new(Roles, [Approver(AirMgr, Manager), Approver(AirMgr2, Manager), Approver(AirHod, Hod), Approver(SeaMgr, Manager), Approver(SeaHod, Hod), Approver(TheGm, Gm)],
            staff ?? Staff, delegations ?? [], allowed ?? Allowed, Rules, Today);

    private static List<ApprovalStep> Steps(decimal airMargin, decimal seaMargin)
    {
        var air = new[] { new Pricing.ActivityMargin(1, 1000, airMargin) };
        var sea = new[] { new Pricing.ActivityMargin(2, 1000, seaMargin) };
        return [.. new ApprovalEngine().Evaluate(new ApprovalContext
        {
            AsOf = Today, LegalEntityId = Uae, QuoteType = "SPOT", Activities = [.. air, .. sea], TotalSellBase = 2000, TotalMarginBase = airMargin + seaMargin,
            Departments = [new DepartmentShare(Air, "Air", "1. Air", air, 1000, airMargin), new DepartmentShare(Sea, "Sea", "2. Sea", sea, 1000, seaMargin)]
        }, Rules, [])];
    }

    [Fact]
    public void Every_department_reviews_and_approves_and_the_gm_joins_only_below_target()
    {
        var good = Directory().Route(Steps(100, 100), Uae, ByExec);
        Assert.Equal([(1, (long?)Air, (long?)Manager), (1, Sea, Manager), (2, Air, Hod), (2, Sea, Hod)], good.Select(s => (s.StepNo, s.DepartmentId, s.RequiredRoleId)));

        var gm = Directory().Route(Steps(100, 10), Uae, ByExec).Last();
        Assert.Equal((3, null, Gm), (gm.StepNo, gm.DepartmentId, gm.RequiredRoleId));
    }

    [Fact]
    public void One_department_does_not_wait_for_another_but_the_gm_waits_for_all()
    {
        (int, long?)[] pending = [(2, Air), (1, Sea), (2, Sea), (3, null)];
        Assert.True(ApproverDirectory.IsOpen(2, Air, pending));
        Assert.True(ApproverDirectory.IsOpen(1, Sea, pending));
        Assert.False(ApproverDirectory.IsOpen(2, Sea, pending));
        Assert.False(ApproverDirectory.IsOpen(3, null, pending));
    }

    [Fact]
    public void Only_the_role_in_that_department_may_decide()
    {
        var airReview = new StepTarget(Uae, Air, Manager);
        var d = Directory();
        Assert.True(d.MayDecide(AirMgr, airReview, ByExec).Allowed);
        Assert.False(d.MayDecide(SeaMgr, airReview, ByExec).Allowed);
        Assert.Equal(new StepAuthority(true, Higher: true), d.MayDecide(AirHod, airReview, ByExec));  // in place of the Manager
        Assert.Equal(new StepAuthority(true, Higher: true), d.MayDecide(TheGm, airReview, ByExec));
        Assert.False(d.MayDecide(SeaHod, airReview, ByExec).Allowed);
        Assert.False(d.MayDecide(AirMgr, airReview with { RoleId = Hod }, ByExec).Allowed);
        Assert.False(d.MayDecide(TheGm, airReview, new HashSet<long> { TheGm }).Allowed);
        Assert.False(d.MayDecide(AirMgr, airReview with { LegalEntityId = Ksa }, ByExec).Allowed);
        Assert.False(d.MayDecide(AirMgr, airReview, new HashSet<long> { AirMgr }).Allowed);
        Assert.True(d.MayDecide(TheGm, new StepTarget(Uae, null, Gm), ByExec).Allowed);
        Assert.False(d.MayDecide(AirHod, new StepTarget(Uae, null, Gm), ByExec).Allowed);
    }

    [Fact]
    public void A_department_without_a_manager_goes_straight_to_its_hod()
    {
        var steps = Directory([Member(Air, AirHod, Hod), Member(Sea, SeaMgr, Manager), Member(Sea, SeaHod, Hod)]).Route(Steps(100, 100), Uae, ByExec);
        var air = Assert.Single(steps, s => s.DepartmentId == Air);
        Assert.Equal((2, Hod), (air.StepNo, air.RequiredRoleId));
        Assert.Contains("No other Manager in Air", air.Reason);
    }

    [Fact]
    public void When_the_hod_prepared_the_quote_the_gm_approves_that_part_once()
    {
        var steps = Directory().Route(Steps(10, 100), Uae, new HashSet<long> { AirHod });
        var gm = Assert.Single(steps, s => s.RequiredRoleId == Gm);
        Assert.Equal((3, null), (gm.StepNo, gm.DepartmentId));
        Assert.Contains("No other HOD in Air", gm.Reason);
        Assert.Contains("below target", gm.Reason);
        Assert.DoesNotContain(steps, s => s.DepartmentId == Air && s.RequiredRoleId == Hod);
    }

    [Fact]
    public void Submitting_stops_when_nobody_can_approve()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => Directory().Route(Steps(10, 100), Uae, new HashSet<long> { TheGm }));
        Assert.Contains("as GM", ex.Message);
        Assert.Throws<BusinessRuleException>(() => Directory([]).Route(Steps(100, 100), Ksa, ByExec));
    }

    [Fact]
    public void The_delegation_rules_say_who_can_receive_what()
    {
        var d = Directory();
        long[] To(long user) => [.. d.OptionsFor(user).SelectMany(o => o.Candidates).Select(c => c.UserId)];
        Assert.Equal([AirMgr2, SeaMgr], To(AirMgr));              // Manager to Managers, any department
        Assert.Equal([AirMgr, AirMgr2, SeaHod], To(AirHod));      // HOD to own Managers and other HODs, not to the Sea Manager
        Assert.Empty(To(TheGm));                                  // no rule yet
        var withGm = Directory(allowed: [.. Allowed, new() { FromRoleId = Gm, ToRoleId = Hod }]);
        Assert.Equal([AirHod, SeaHod], withGm.OptionsFor(TheGm).Single().Candidates.Select(c => c.UserId));
    }

    [Fact]
    public void A_delegation_counts_for_its_role_department_and_period_only()
    {
        ApprovalDelegation Give(DateTime from, DateTime? to) => new() { LegalEntityId = Uae, FromUserId = AirHod, ToUserId = SeaHod, RoleId = Hod, DepartmentId = Air, ValidFrom = from, ValidTo = to };
        StepAuthority Try(ApprovalDelegation x, StepTarget t, HashSet<long>? by = null) => Directory(delegations: [x]).MayDecide(SeaHod, t, by ?? ByExec);
        var approval = new StepTarget(Uae, Air, Hod);
        var now = Give(Today, Today);
        Assert.Equal(new StepAuthority(true, AirHod), Try(now, approval));
        Assert.Equal(new StepAuthority(true, AirHod, Higher: true), Try(now, approval with { RoleId = Manager }));  // as the HOD could
        Assert.False(Try(now, approval with { DepartmentId = 99 }).Allowed);
        Assert.False(Try(Give(Today.AddDays(1), null), approval).Allowed);
        Assert.False(Try(Give(Today.AddDays(-5), Today.AddDays(-1)), approval).Allowed);
        Assert.False(Try(now, approval, [AirHod]).Allowed);       // the HOD's own quotation does not come back through a delegate
        var gone = Directory([Member(Sea, SeaHod, Hod)], [now]);  // the HOD left the department
        Assert.False(gone.MayDecide(SeaHod, approval, ByExec).Allowed);
    }

    [Fact]
    public void A_department_can_forward_to_the_gm_while_somebody_else_has_that_role()
    {
        Assert.Equal(Gm, Directory().ForwardRole(Uae, ByExec)?.RoleId);
        Assert.Null(Directory().ForwardRole(Uae, new HashSet<long> { TheGm }));
        Assert.Null(Directory().ForwardRole(Ksa, ByExec));
    }

    [Fact]
    public void A_step_handed_over_is_for_that_person_and_can_be_taken_back()
    {
        var step = new StepTarget(Uae, Air, Hod, AssignedToId: AirMgr, OnBehalfOfId: AirHod);
        var d = Directory();
        Assert.Equal(new StepAuthority(true, AirHod), d.MayDecide(AirMgr, step, ByExec));
        Assert.Equal(new StepAuthority(true), d.MayDecide(AirHod, step, ByExec));
        Assert.False(d.MayDecide(SeaHod, step, ByExec).Allowed);
        Assert.Empty(d.CandidatesFor(AirMgr, step, ByExec));      // not passed on again
    }
}
