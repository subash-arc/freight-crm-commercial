using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Pricing;

/// <summary>
/// Prices the lines of a managed logistics quote that follow the provider costs, before <see cref="QuoteCalculator"/> runs.
///
/// Rules:
///   open book    a provider cost is sold at what the provider charges us and stays out of the margin; a fee "% of provider
///                costs" is worked out on the included provider costs of the same option (monthly, or one-off for a ONCE fee)
///   fixed price  a provider cost is an ordinary line with a buy and a sell rate; a fee as a % of costs the customer does
///                not see is refused
/// </summary>
public static class ManagedPricing
{
    /// <summary>Applies the price model of the version to every charge. Nothing happens on a type without provider costs.</summary>
    public static void Apply(QuoteVersionBundle b, FxTable fx, IReadOnlySet<long> providerCosts)
    {
        if (providerCosts.Count == 0) return;
        foreach (var c in b.Charges) ApplyToLine(c, b.Version.PriceModel, providerCosts);

        var optionOf = b.Legs.ToDictionary(l => l.QuoteLegId!.Value, l => l.QuoteOptionId);
        foreach (var fee in b.Charges.Where(c => c.Basis == ChargeBasis.PctOfFreight))
        {
            var costs = b.Charges.Where(c => providerCosts.Contains(c.ChargeCodeId) && QuoteCalculator.IsIncluded(c) && c.SellRate is not null
                && optionOf[c.QuoteLegId] == optionOf[fee.QuoteLegId]);
            // without a term everything is charged once, so the fee covers all of it
            if (b.Version.TermMonths is not null) costs = costs.Where(c => IsOnce(c) == IsOnce(fee));
            fee.Quantity = Money.Round(fx.FromBase(costs.Sum(c => fx.SellToBase(
                QuoteCalculator.LineAmount(c.Basis, c.Quantity, c.SellRate!.Value, c.SellMinAmount, c.RatePeriod), c.SellCurrencyId)), fee.SellCurrencyId));
        }
    }

    /// <summary>The rules one line follows by itself, also used when it is saved.</summary>
    public static void ApplyToLine(QuoteCharge c, string? priceModel, IReadOnlySet<long> providerCosts)
    {
        if (providerCosts.Count == 0) return;
        var line = c.Description ?? $"Charge line {c.SeqNo}";
        EnsureFits(line, providerCosts.Contains(c.ChargeCodeId), priceModel, c.Basis, c.RatePeriod, c.BuyRate, c.SellRate);
        if (!providerCosts.Contains(c.ChargeCodeId)) return;

        if (priceModel == PriceModel.OpenBook)
        {
            QuoteCalculator.EnsureBuyCurrency(c.BuyRate, c.BuyCurrencyId, line);
            (c.SellRate, c.SellMinAmount) = (c.BuyRate, c.BuyRate is null ? null : c.BuyMinAmount);
            c.SellCurrencyId = c.BuyCurrencyId ?? c.SellCurrencyId;
            (c.BillingBehaviour, c.IsPassThrough) = (BillingBehaviour.AtCost, true);
        }
        else if (c.IsPassThrough)
        {
            // it was open book before: the line earns or loses margin again
            (c.BillingBehaviour, c.IsPassThrough) = (BillingBehaviour.Margin, false);
        }
    }

    /// <summary>Stops a line that the price model cannot price, on a quote or a template.</summary>
    public static void EnsureFits(string line, bool isProviderCost, string? priceModel, string? basis, string? ratePeriod, decimal? buyRate, decimal? sellRate)
    {
        var openBook = priceModel == PriceModel.OpenBook;
        if (basis == ChargeBasis.PctOfFreight)
        {
            if (isProviderCost) throw new BusinessRuleException($"{line}: only the management fee can be a % of provider costs.");
            if (!openBook) throw new BusinessRuleException($"{line}: a fee as a % of provider costs needs the open-book price model. Use an amount on a fixed price.");
            if (ratePeriod is RatePeriod.Day or RatePeriod.Week)
                throw new BusinessRuleException($"{line}: a fee as a % of provider costs is charged per month or once.");
            if (buyRate is not null) throw new BusinessRuleException($"{line}: a fee as a % of provider costs has no buy rate.");
        }
        if (openBook && isProviderCost && buyRate is null && sellRate is not null)
            throw new BusinessRuleException($"{line}: enter the provider's rate as the buy rate. On an open-book quotation the customer pays that rate.");
    }

    private static bool IsOnce(QuoteCharge c) => c.RatePeriod == RatePeriod.Once;
}
