using Trident.Crm.Business.Approval;
using Trident.Crm.Business.Lifecycle;
using Trident.Crm.Business.Pricing;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Tests;

public class ApprovalEngineTests
{
    private const long Entity = 1, Sea = 1, Customs = 2, HodRole = 4, GmRole = 5;

    private static readonly ApprovalRule[] Rules =
    [
        new() { ApprovalRuleId = 1, RuleCode = "LINE_MANAGER", ConditionType = "ALWAYS", ApproverType = "LINE_MANAGER", StepNo = 1, IsActive = true },
        new() { ApprovalRuleId = 2, RuleCode = "BELOW_TARGET", ConditionType = "MARGIN_BELOW_TARGET", ApproverType = "ROLE", RequiredRoleId = HodRole, StepNo = 2, IsActive = true },
        new() { ApprovalRuleId = 3, RuleCode = "BELOW_FLOOR", ConditionType = "MARGIN_BELOW_FLOOR", ApproverType = "ROLE", RequiredRoleId = GmRole, StepNo = 3, IsActive = true },
        new() { ApprovalRuleId = 4, RuleCode = "CREDIT", ConditionType = "CREDIT_LIMIT_BREACH", ApproverType = "ROLE", RequiredRoleId = GmRole, StepNo = 3, IsActive = true }
    ];

    private static readonly MarginPolicy[] Policies =
    [
        new() { LegalEntityId = Entity, ServiceTypeId = Sea, QuoteType = "ANY", TargetMarginPct = 5, FloorMarginPct = 0, DefaultValidityDays = 14, ValidFrom = new DateTime(2026, 1, 1), IsActive = true },
        new() { LegalEntityId = Entity, ServiceTypeId = Customs, QuoteType = "ANY", TargetMarginPct = 20, FloorMarginPct = 0, DefaultValidityDays = 30, ValidFrom = new DateTime(2026, 1, 1), IsActive = true }
    ];

    private static ApprovalContext Ctx(params ActivityMargin[] a) => new()
    {
        LegalEntityId = Entity, QuoteType = "SPOT", Activities = a, CreatorLineManagerId = 42,
        TotalSellBase = a.Sum(x => x.SellBase), TotalMarginBase = a.Sum(x => x.MarginBase), AsOf = new DateTime(2026, 12, 16)
    };

    [Fact]
    public void At_or_above_target_needs_only_the_line_manager()
    {
        var steps = new ApprovalEngine().Evaluate(Ctx(new ActivityMargin(Sea, 1000, 60)), Rules, Policies);
        var s = Assert.Single(steps);
        Assert.Equal(42, s.AssignedToId);
    }

    [Fact]
    public void Each_activity_is_judged_against_its_own_target()
    {
        // sea 6% passes its 5% target; customs 10% misses its 20% target → HOD
        var steps = new ApprovalEngine().Evaluate(Ctx(new ActivityMargin(Sea, 1000, 60), new ActivityMargin(Customs, 500, 50)), Rules, Policies);
        Assert.Equal([1, 2], steps.Select(s => s.StepNo));
        Assert.Equal(HodRole, steps[1].RequiredRoleId);
    }

    [Fact]
    public void Loss_making_quote_goes_to_line_manager_hod_and_gm()
    {
        var steps = new ApprovalEngine().Evaluate(Ctx(new ActivityMargin(Sea, 1000, -20)), Rules, Policies);
        Assert.Equal([1, 2, 3], steps.Select(s => s.StepNo));
    }

    [Fact]
    public void Credit_breach_and_floor_on_the_same_gm_step_are_merged()
    {
        var ctx = Ctx(new ActivityMargin(Sea, 1000, -20));
        ctx = new ApprovalContext
        {
            LegalEntityId = ctx.LegalEntityId, QuoteType = ctx.QuoteType, Activities = ctx.Activities, CreatorLineManagerId = 42,
            TotalSellBase = 1000, CreditLimitBase = 500, OutstandingBase = 0, AsOf = ctx.AsOf
        };
        var gm = new ApprovalEngine().Evaluate(ctx, Rules, Policies).Single(s => s.StepNo == 3);
        Assert.Contains("below floor", gm.Reason);
        Assert.Contains("credit limit", gm.Reason);
    }

    [Fact]
    public void Missing_line_manager_is_reported()
    {
        var ctx = new ApprovalContext { AsOf = new(2026, 12, 16), LegalEntityId = Entity, QuoteType = "SPOT", Activities = [new ActivityMargin(Sea, 100, 10)] };
        Assert.Throws<Common.BusinessRuleException>(() => new ApprovalEngine().Evaluate(ctx, Rules, Policies));
    }

    [Fact]
    public void Activity_without_a_policy_falls_back_to_five_percent()
    {
        var steps = new ApprovalEngine().Evaluate(Ctx(new ActivityMargin(99, 1000, 30)), Rules, Policies);
        Assert.Contains(steps, s => s.StepNo == 2);
    }
}

public class LifecycleTests
{
    [Theory]
    [InlineData(VersionStatus.Draft, VersionStatus.PendingApproval, true)]
    [InlineData(VersionStatus.Released, VersionStatus.Sent, true)]
    [InlineData(VersionStatus.Sent, VersionStatus.Accepted, true)]
    [InlineData(VersionStatus.Countered, VersionStatus.Superseded, true)]
    [InlineData(VersionStatus.Draft, VersionStatus.Sent, false)]
    [InlineData(VersionStatus.Sent, VersionStatus.Draft, false)]
    [InlineData(VersionStatus.Accepted, VersionStatus.Declined, false)]
    public void Version_transitions(string from, string to, bool allowed) => Assert.Equal(allowed, QuoteLifecycle.CanMove(from, to));

    [Theory]
    [InlineData(HeaderStatus.InPreparation, HeaderStatus.Quoted)] // first offer, and also after expiry, withdrawal or reopening
    [InlineData(HeaderStatus.Quoted, HeaderStatus.Quoted)]
    [InlineData(HeaderStatus.Negotiating, HeaderStatus.Negotiating)]
    public void Sending_makes_a_quote_quoted_unless_it_is_being_negotiated(string before, string after) =>
        Assert.Equal(after, QuoteLifecycle.HeaderStatusAfterSend(before));

    [Theory]
    [InlineData(VersionStatus.Sent, true)]
    [InlineData(VersionStatus.Expired, true)]
    [InlineData(VersionStatus.Superseded, true)]
    [InlineData(VersionStatus.Withdrawn, true)]
    [InlineData(VersionStatus.Draft, false)]
    [InlineData(VersionStatus.PendingApproval, false)]
    [InlineData(VersionStatus.Accepted, false)]
    public void Versions_that_can_be_revised(string status, bool allowed) => Assert.Equal(allowed, QuoteLifecycle.CanRevise(status));

    [Fact]
    public void An_expired_quote_is_still_open()
    {
        Assert.DoesNotContain(HeaderStatus.Expired, HeaderStatus.Closed);
        Assert.Contains(HeaderStatus.Lost, HeaderStatus.Closed);
    }

    private static QuoteVersion V(int no, string status) => new() { QuoteVersionId = no * 10, VersionNo = no, VersionStatus = status };

    [Fact]
    public void Discarding_a_revision_goes_back_to_the_offer_with_the_customer()
    {
        Assert.Equal((10L, HeaderStatus.Quoted), Back(V(1, VersionStatus.Sent)));
        Assert.Equal((10L, HeaderStatus.Negotiating), Back(V(1, VersionStatus.Countered)));
        Assert.Equal((20L, HeaderStatus.Negotiating), Back(V(1, VersionStatus.Superseded), V(2, VersionStatus.Sent)));
    }

    [Fact]
    public void Discarding_a_revision_of_an_expired_offer_leaves_the_quote_expired() =>
        Assert.Equal((20L, HeaderStatus.Expired), Back(V(1, VersionStatus.Expired), V(2, VersionStatus.Expired)));

    [Fact]
    public void The_only_version_cannot_be_discarded()
    {
        Assert.Null(QuoteLifecycle.AfterDiscard([]));
        Assert.Null(QuoteLifecycle.AfterDiscard([V(1, VersionStatus.Withdrawn)]));
    }

    private static (long, string) Back(params QuoteVersion[] others)
    {
        var (version, status) = QuoteLifecycle.AfterDiscard(others)!.Value;
        return (version.QuoteVersionId!.Value, status);
    }

    [Fact]
    public void Reopening_counts_ninety_days_from_the_last_time_the_quote_was_closed()
    {
        QuoteStatusHistory At(string to, int month, string level = "HEADER") => new() { StatusLevel = level, ToStatus = to, ChangedAt = new DateTime(2026, month, 1, 15, 0, 0) };
        QuoteStatusHistory[] log = [At(HeaderStatus.Lost, 1), At(HeaderStatus.InPreparation, 2), At(HeaderStatus.Lost, 3), At(HeaderStatus.Lost, 6, "VERSION")];
        Assert.Equal(new DateTime(2026, 5, 30), QuoteLifecycle.ReopenUntil(HeaderStatus.Lost, log));
        Assert.Null(QuoteLifecycle.ReopenUntil(HeaderStatus.Won, log));
    }
}

public class WebhookTests
{
    [Theory]
    [InlineData("*", "quote.accepted", true)]
    [InlineData("quote.accepted, rate.*", "rate.batch.published", true)]
    [InlineData("quote.*", "quote.version.sent", true)]
    [InlineData("quote.accepted", "quote.lost", false)]
    public void Event_filter(string filter, string evt, bool match) => Assert.Equal(match, WebhookDispatchService.Matches(filter, evt));

    [Fact]
    public void Signature_is_hmac_sha256_of_timestamp_and_body()
    {
        // echo -n '1700000000.{"a":1}' | openssl dgst -sha256 -hmac secret
        Assert.Equal("49f24e537407743fa4a0242bb63b94b9a47ee99cbbe071ccd8a22550ae411686",
            WebhookDispatchService.Sign("secret", "1700000000", "{\"a\":1}"));
    }
}
