using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;

namespace Trident.Crm.Business.Pricing;

/// <summary>Margin figures for one activity (service type) on the priced option; drives approval routing.</summary>
public sealed record ActivityMargin(long ServiceTypeId, decimal SellBase, decimal MarginBase)
{
    public decimal? MarginPct => SellBase == 0 ? null : Money.Round(MarginBase / SellBase * 100m, 4);
}

/// <summary>
/// Owed, monthly and one-off sell amounts are in base currency and are what the customer owes us: all lines except duties and
/// import VAT, over the whole term, per month and once. Monthly is null without a contract term.
/// </summary>
public sealed record QuoteCalculationResult(long? PricedOptionId, IReadOnlyList<ActivityMargin> Activities,
    decimal? MonthlySellBase = null, decimal OneOffSellBase = 0m, decimal OwedSellBase = 0m);

/// <summary>
/// Prices every charge line and rolls totals up to leg, option and version, in place on the bundle.
///
/// Rules:
///   amount  = rate × quantity (percentage bases: quantity is the value, rate is the %), never below the minimum
///   base    = amount converted with the version's FX snapshot (costs include the FX buffer)
///   margin  = sell − buy in base currency; pass-through lines (duties, import VAT) carry no margin and are left out
///             of margin % so an import with duty does not look like a 3% deal
///   totals  = INCLUDED lines only; OPTIONAL, SUBJECT_TO and AT_ACTUALS lines are priced but not added up
///   version = the selected option, else the first option
///   term    = with a contract term, a line holds the amount of one month (rate per day × 30, per week × 52 / 12) and
///             counts once per month of the term; ONCE lines count once. Leg, option and version totals, tax and margin
///             are over the whole term.
/// </summary>
public static class QuoteCalculator
{
    public static QuoteCalculationResult Calculate(QuoteVersionBundle b, FxTable fx, IReadOnlyDictionary<long, decimal> taxRatePctById,
        IReadOnlySet<long>? providerCosts = null)
    {
        var legService = b.Legs.ToDictionary(l => l.QuoteLegId!.Value, l => l.ServiceTypeId);
        var term = b.Version.TermMonths;

        foreach (var c in b.Charges)
        {
            EnsureBuyCurrency(c.BuyRate, c.BuyCurrencyId, c.Description ?? $"Charge line {c.SeqNo}");
            if (term is null && RatePeriod.NeedsTerm(c.RatePeriod))
                throw new BusinessRuleException($"{c.Description ?? $"Charge line {c.SeqNo}"}: a rate per {c.RatePeriod!.ToLowerInvariant()} needs the contract term in months.");
            c.BuyAmount = c.BuyRate is null ? null : Money.Round(LineAmount(c.Basis, c.Quantity, c.BuyRate.Value, c.BuyMinAmount, c.RatePeriod));
            c.SellAmount = c.SellRate is null ? null : Money.Round(LineAmount(c.Basis, c.Quantity, c.SellRate.Value, c.SellMinAmount, c.RatePeriod));

            c.BuyAmountBase = c.BuyAmount is null ? 0m : Money.Round(fx.BuyToBase(c.BuyAmount.Value, c.BuyCurrencyId!.Value));
            c.SellAmountBase = c.SellAmount is null ? 0m : Money.Round(fx.SellToBase(c.SellAmount.Value, c.SellCurrencyId));

            var taxPct = c.TaxCodeId is { } t && taxRatePctById.TryGetValue(t, out var pct) ? pct : 0m;
            c.TaxAmount = c.SellAmount is null ? null : Money.Round(c.SellAmount.Value * taxPct / 100m);
            c.MarginBase = IsPassThrough(c) ? 0m : c.SellAmountBase - c.BuyAmountBase;
        }

        foreach (var leg in b.Legs)
        {
            var lines = b.Charges.Where(c => c.QuoteLegId == leg.QuoteLegId && IsIncluded(c)).ToList();
            leg.LegBuyBase = Money.Round(lines.Sum(c => Times(c, term) * (c.BuyAmountBase ?? 0m)));
            leg.LegSellBase = Money.Round(lines.Sum(c => Times(c, term) * (c.SellAmountBase ?? 0m)));
        }

        foreach (var opt in b.Options)
        {
            var lines = ChargesOf(b, opt.QuoteOptionId!.Value).ToList();
            var marginLines = lines.Where(c => !IsPassThrough(c)).ToList();
            opt.TotalBuyBase = Money.Round(lines.Sum(c => Times(c, term) * (c.BuyAmountBase ?? 0m)));
            opt.TotalSellBase = Money.Round(lines.Sum(c => Times(c, term) * (c.SellAmountBase ?? 0m)));
            opt.MarginBase = Money.Round(marginLines.Sum(c => Times(c, term) * (c.MarginBase ?? 0m)));
            var sell = marginLines.Sum(c => Times(c, term) * (c.SellAmountBase ?? 0m));
            opt.MarginPct = sell == 0 ? null : Money.Round(opt.MarginBase.Value / sell * 100m, 4);
        }

        var priced = b.Options.FirstOrDefault(o => o.IsSelected) ?? b.Options.OrderBy(o => o.SortNo).FirstOrDefault();
        var v = b.Version;
        var activities = new List<ActivityMargin>();
        if (priced is null)
        {
            v.TotalBuyBase = v.TotalSellBase = v.TotalPassThroughBase = v.MarginBase = v.TotalSellQuoteCcy = v.TotalTaxQuoteCcy = 0m;
            v.MarginPct = v.MonthlySellQuoteCcy = v.OneOffSellQuoteCcy = null;
            v.SelectedOptionId = null;
            return new QuoteCalculationResult(null, activities);
        }

        var pricedLines = ChargesOf(b, priced.QuoteOptionId!.Value).ToList();
        v.SelectedOptionId = priced.IsSelected ? priced.QuoteOptionId : null;
        v.TotalBuyBase = priced.TotalBuyBase;
        v.TotalSellBase = priced.TotalSellBase;
        v.TotalPassThroughBase = Money.Round(pricedLines.Where(IsPassThrough).Sum(c => Times(c, term) * (c.SellAmountBase ?? 0m)));
        v.MarginBase = priced.MarginBase;
        v.MarginPct = priced.MarginPct;
        if (term is { } months)
        {
            // the customer sees all three figures, so they have to add up to the cent
            v.MonthlySellQuoteCcy = Money.Round(fx.FromBase(SellBase(pricedLines.Where(c => !IsOneOff(c))), v.QuoteCurrencyId));
            v.OneOffSellQuoteCcy = Money.Round(fx.FromBase(SellBase(pricedLines.Where(IsOneOff)), v.QuoteCurrencyId));
            v.TotalSellQuoteCcy = v.MonthlySellQuoteCcy * months + v.OneOffSellQuoteCcy;
        }
        else
        {
            v.MonthlySellQuoteCcy = v.OneOffSellQuoteCcy = null;
            v.TotalSellQuoteCcy = Money.Round(fx.FromBase(priced.TotalSellBase ?? 0m, v.QuoteCurrencyId));
        }
        var optionTaxBase = pricedLines.Where(c => c.TaxAmount is > 0)
            .Sum(c => Times(c, term) * fx.SellToBase(c.TaxAmount!.Value, c.SellCurrencyId));
        v.TotalTaxQuoteCcy = Money.Round(fx.FromBase(optionTaxBase, v.QuoteCurrencyId));

        activities = pricedLines.Where(c => !IsPassThrough(c))
            .GroupBy(c => legService[c.QuoteLegId])
            .Select(g => new ActivityMargin(g.Key, Money.Round(g.Sum(c => Times(c, term) * (c.SellAmountBase ?? 0m))), Money.Round(g.Sum(c => Times(c, term) * (c.MarginBase ?? 0m)))))
            .ToList();
        // provider costs passed on at cost earn nothing, but the customer still owes them to us
        var owed = pricedLines.Where(c => !IsPassThrough(c) || providerCosts?.Contains(c.ChargeCodeId) == true).ToList();
        return new QuoteCalculationResult(priced.QuoteOptionId, activities,
            term is null ? null : SellBase(owed.Where(c => !IsOneOff(c))), SellBase(owed.Where(IsOneOff)),
            Money.Round(owed.Sum(c => Times(c, term) * (c.SellAmountBase ?? 0m))));
    }

    /// <summary>
    /// What the customer can owe at one time, for the credit check. A single job is owed in full. A contract is billed month by
    /// month, so it is the one-off part, the month being worked and the months the credit period lets run unpaid.
    /// </summary>
    public static decimal CreditExposure(QuoteCalculationResult calc, int creditDays) =>
        calc.MonthlySellBase is { } monthly
            ? Math.Min(calc.OwedSellBase, Money.Round(calc.OneOffSellBase + monthly * (1m + creditDays / 30m)))
            : calc.OwedSellBase;

    /// <summary>The amount of a line, never below the minimum. A rate per day or week gives the amount of one month.</summary>
    public static decimal LineAmount(string basis, decimal quantity, decimal rate, decimal? minimum, string? ratePeriod = null)
    {
        var amount = RatePeriod.PerMonth(ratePeriod, ChargeBasis.IsPercentage(basis) ? quantity * rate / 100m : quantity * rate);
        return minimum is { } min && amount < min ? min : amount;
    }

    /// <summary>
    /// A buy rate without its currency cannot be converted. It is refused rather than counted as no cost, which would
    /// inflate the margin and let the quote pass approval, or guessed, which could be wrong by the exchange rate.
    /// </summary>
    public static void EnsureBuyCurrency(decimal? buyRate, long? buyCurrencyId, string line)
    {
        if (buyRate is not null && buyCurrencyId is null)
            throw new BusinessRuleException($"{line}: choose the buy currency for the buy rate.");
    }

    /// <summary>Sell and margin of every leg after <see cref="Calculate"/>, over the whole term and without pass-through lines.</summary>
    public static Dictionary<long, ActivityMargin> LegMargins(QuoteVersionBundle b)
    {
        var lines = b.Charges.Where(c => IsIncluded(c) && !IsPassThrough(c)).ToLookup(c => c.QuoteLegId);
        var term = b.Version.TermMonths;
        return b.Legs.ToDictionary(l => l.QuoteLegId!.Value, l => new ActivityMargin(l.ServiceTypeId,
            Money.Round(lines[l.QuoteLegId!.Value].Sum(c => Times(c, term) * (c.SellAmountBase ?? 0m))),
            Money.Round(lines[l.QuoteLegId!.Value].Sum(c => Times(c, term) * (c.MarginBase ?? 0m)))));
    }

    public static bool IsPassThrough(Models.Quotes.QuoteCharge c) => c.IsPassThrough || c.ChargeCategory == "PASS_THROUGH";
    public static bool IsIncluded(Models.Quotes.QuoteCharge c) => c.ChargeStatus == "INCLUDED";

    private static bool IsOneOff(Models.Quotes.QuoteCharge c) => c.RatePeriod == RatePeriod.Once;

    /// <summary>How often the amount of a line counts in the totals: once per month of the term, or once.</summary>
    private static int Times(Models.Quotes.QuoteCharge c, int? termMonths) => IsOneOff(c) ? 1 : termMonths ?? 1;

    private static decimal SellBase(IEnumerable<Models.Quotes.QuoteCharge> lines) => Money.Round(lines.Sum(c => c.SellAmountBase ?? 0m));

    private static IEnumerable<Models.Quotes.QuoteCharge> ChargesOf(QuoteVersionBundle b, long optionId)
    {
        var legIds = b.Legs.Where(l => l.QuoteOptionId == optionId).Select(l => l.QuoteLegId).ToHashSet();
        return b.Charges.Where(c => legIds.Contains(c.QuoteLegId) && IsIncluded(c));
    }
}
