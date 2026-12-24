using System.Globalization;
using Trident.Crm.Business.Pricing;
using Trident.Crm.Models.MasterData;

namespace Trident.Crm.Business.Approval;

/// <summary>Everything the engine needs to decide who must sign off a version.</summary>
public sealed class ApprovalContext
{
    public required long LegalEntityId { get; init; }
    public required string QuoteType { get; init; }
    /// <summary>Policies without a quotation type apply to all of them.</summary>
    public long? QuotationTypeId { get; init; }
    public string? CustomerSegment { get; init; }
    public required IReadOnlyList<ActivityMargin> Activities { get; init; }
    /// <summary>The departments in the quote; needed when a rule asks for a department's approval.</summary>
    public IReadOnlyList<DepartmentShare> Departments { get; init; } = [];
    public decimal TotalMarginBase { get; init; }
    public decimal TotalSellBase { get; init; }
    /// <summary>What the customer can owe at one time under this quote; null = the whole quote.</summary>
    public decimal? CreditExposureBase { get; init; }
    public int ValidityDays { get; init; }
    public int? PaymentTermsDays { get; init; }
    public int? CustomerCreditTermsDays { get; init; }
    /// <summary>Customer credit limit and outstanding balance, already in base currency; null when not tracked.</summary>
    public decimal? CreditLimitBase { get; init; }
    public decimal OutstandingBase { get; init; }
    public bool HasManualBuyRate { get; init; }
    /// <summary>The line manager, or the next person up who may approve.</summary>
    public long? CreatorLineManagerId { get; init; }
    /// <summary>Today in the legal entity of the quote.</summary>
    public required DateTime AsOf { get; init; }
}

public sealed record ApprovalStep(long? ApprovalRuleId, int StepNo, long? RequiredRoleId, long? AssignedToId, string Reason,
    long? DepartmentId = null, string? DepartmentName = null, string? ScopeText = null, decimal? SellBase = null, decimal? MarginBase = null);

/// <summary>
/// Turns margin policies (per activity) and approval rules (data, not code) into approval steps.
/// With the seeded rules: every department in the quote reviews (Manager) and approves (HOD) its own services; any activity
/// below its own target or floor, or a credit breach, adds the GM. Each activity is judged against its own policy.
/// A DEPARTMENT rule gives one step per department and looks at the margin of that department's services only.
/// </summary>
public sealed class ApprovalEngine
{
    /// <summary>Used when an activity has no margin policy yet, so a missing row never waves a quote through.</summary>
    public const decimal FallbackTargetPct = 5m;
    public const decimal FallbackFloorPct = 0m;

    public IReadOnlyList<ApprovalStep> Evaluate(ApprovalContext ctx, IEnumerable<ApprovalRule> rules,
        IReadOnlyList<MarginPolicy> policies, IReadOnlyDictionary<long, string>? serviceNames = null)
    {
        var steps = new List<ApprovalStep>();
        var activeRules = rules.Where(r => r.IsActive && (r.LegalEntityId is null || r.LegalEntityId == ctx.LegalEntityId))
                               .OrderBy(r => r.StepNo).ToList();

        foreach (var rule in activeRules)
        {
            if (rule.ApproverType == "DEPARTMENT")
            {
                foreach (var d in ctx.Departments)
                    if (Check(rule, ctx, d.Activities, d.MarginBase, policies, serviceNames) is { } why)
                        steps.Add(new ApprovalStep(rule.ApprovalRuleId, rule.StepNo, rule.RequiredRoleId, null, why, d.DepartmentId, d.Name, d.ScopeText, d.SellBase, d.MarginBase));
                continue;
            }
            var reason = Check(rule, ctx, ctx.Activities, ctx.TotalMarginBase, policies, serviceNames);
            if (reason is null) continue;

            long? assignee = null;
            if (rule.ApproverType == "LINE_MANAGER")
            {
                assignee = ctx.CreatorLineManagerId
                    ?? throw new Common.BusinessRuleException("Nobody above you can approve this quote. Ask your administrator to set your line manager, and to check that someone in that line has a role that approves quotations.");
            }
            steps.Add(new ApprovalStep(rule.ApprovalRuleId, rule.StepNo, rule.RequiredRoleId, assignee, reason));
        }

        // one step per (step no, department, approver): merge reasons of rules that land on the same person or role
        return steps
            .GroupBy(s => (s.StepNo, s.DepartmentId, s.RequiredRoleId, s.AssignedToId))
            .Select(g => g.First() with { Reason = string.Join("; ", g.Select(s => s.Reason).Distinct()) })
            .OrderBy(s => s.StepNo)
            .ToList();
    }

    private static string? Check(ApprovalRule rule, ApprovalContext ctx, IReadOnlyList<ActivityMargin> activities, decimal margin, IReadOnlyList<MarginPolicy> policies,
        IReadOnlyDictionary<long, string>? names)
    {
        string Name(long id) => names is not null && names.TryGetValue(id, out var n) ? n : $"service {id}";
        static string Pct(decimal? v) => v is null ? "n/a" : v.Value.ToString("0.##", CultureInfo.InvariantCulture) + "%";

        switch (rule.ConditionType)
        {
            case "ALWAYS":
                return "Standard sign-off";

            case "MARGIN_BELOW_TARGET":
            {
                var hits = activities
                    .Select(a => (a, p: PolicyFor(a.ServiceTypeId, ctx, policies)))
                    .Where(x => x.a.MarginPct is not null && x.a.MarginPct < (x.p?.TargetMarginPct ?? FallbackTargetPct))
                    .Select(x => $"{Name(x.a.ServiceTypeId)} margin {Pct(x.a.MarginPct)} below target {Pct(x.p?.TargetMarginPct ?? FallbackTargetPct)}")
                    .ToList();
                return hits.Count == 0 ? null : string.Join(", ", hits);
            }

            case "MARGIN_BELOW_FLOOR":
            {
                var hits = activities
                    .Select(a => (a, p: PolicyFor(a.ServiceTypeId, ctx, policies)))
                    .Where(x => x.a.MarginPct is not null && x.a.MarginPct < (x.p?.FloorMarginPct ?? FallbackFloorPct))
                    .Select(x => $"{Name(x.a.ServiceTypeId)} margin {Pct(x.a.MarginPct)} below floor {Pct(x.p?.FloorMarginPct ?? FallbackFloorPct)}")
                    .ToList();
                return hits.Count == 0 ? null : string.Join(", ", hits);
            }

            case "MIN_MARGIN_AMOUNT":
            {
                var min = rule.ThresholdValue
                          ?? activities.Select(a => PolicyFor(a.ServiceTypeId, ctx, policies)?.MinMarginAmount).Max();
                return min is not null && margin < min
                    ? $"Margin {margin:0.00} below minimum {min:0.00}" : null;
            }

            case "CREDIT_LIMIT_BREACH":
            {
                var owed = ctx.CreditExposureBase ?? ctx.TotalSellBase;
                var what = owed < ctx.TotalSellBase ? "unpaid share of the contract" : "quote";
                return ctx.CreditLimitBase is { } limit && ctx.OutstandingBase + owed > limit
                    ? $"Outstanding {ctx.OutstandingBase:0.00} + {what} {owed:0.00} exceeds credit limit {limit:0.00}" : null;
            }

            case "MANUAL_BUY_RATE":
                return ctx.HasManualBuyRate ? "Manual buy rate used" : null;

            case "VALIDITY_EXCEEDED":
            {
                var max = rule.ThresholdValue
                          ?? activities.Select(a => (decimal?)PolicyFor(a.ServiceTypeId, ctx, policies)?.DefaultValidityDays).Min();
                return max is not null && ctx.ValidityDays > max ? $"Validity {ctx.ValidityDays} days exceeds {max:0} days" : null;
            }

            case "PAYMENT_TERMS_EXCEEDED":
            {
                var max = rule.ThresholdValue ?? ctx.CustomerCreditTermsDays;
                return max is not null && ctx.PaymentTermsDays is not null && ctx.PaymentTermsDays > max
                    ? $"Payment terms {ctx.PaymentTermsDays} days exceed {max:0} days" : null;
            }

            default:
                return null;
        }
    }

    /// <summary>Most specific policy in force: own quotation type beats blank, exact quote type beats ANY, matching segment beats blank, latest start wins.</summary>
    public static MarginPolicy? PolicyFor(long serviceTypeId, ApprovalContext ctx, IReadOnlyList<MarginPolicy> policies) =>
        policies
            .Where(p => p.IsActive && p.LegalEntityId == ctx.LegalEntityId && p.ServiceTypeId == serviceTypeId)
            .Where(p => p.ValidFrom <= ctx.AsOf && (p.ValidTo is null || p.ValidTo >= ctx.AsOf.Date))
            .Where(p => p.QuoteType == "ANY" || p.QuoteType == ctx.QuoteType)
            .Where(p => p.QuotationTypeId is null || p.QuotationTypeId == ctx.QuotationTypeId)
            .Where(p => p.CustomerSegment is null || p.CustomerSegment == ctx.CustomerSegment)
            .OrderByDescending(p => p.QuotationTypeId is not null)
            .ThenByDescending(p => p.QuoteType == ctx.QuoteType)
            .ThenByDescending(p => p.CustomerSegment is not null)
            .ThenByDescending(p => p.ValidFrom)
            .FirstOrDefault();
}
