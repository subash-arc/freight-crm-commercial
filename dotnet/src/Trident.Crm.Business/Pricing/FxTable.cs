using Trident.Crm.Business.Common;

namespace Trident.Crm.Business.Pricing;

/// <summary>
/// The FX snapshot of one quote version: how many units of base currency (AED for UAE, SAR for KSA) one unit of each
/// currency is worth. Costs are converted with the buffer added, so a volatile buy currency never flatters margin.
/// </summary>
public sealed class FxTable
{
    private readonly Dictionary<long, (decimal Rate, decimal BufferPct)> _rates;
    public long BaseCurrencyId { get; }

    public FxTable(long baseCurrencyId, IEnumerable<(long CurrencyId, decimal RateToBase, decimal BufferPct)> rates)
    {
        BaseCurrencyId = baseCurrencyId;
        _rates = rates.ToDictionary(r => r.CurrencyId, r => (r.RateToBase, r.BufferPct));
        _rates[baseCurrencyId] = (1m, 0m);
    }

    public bool Has(long currencyId) => _rates.ContainsKey(currencyId);

    public decimal RateToBase(long currencyId) =>
        _rates.TryGetValue(currencyId, out var r) ? r.Rate
            : throw new BusinessRuleException($"No exchange rate for currency {currencyId} in this quote's FX snapshot. Refresh FX first.");

    public decimal SellToBase(decimal amount, long currencyId) => amount * RateToBase(currencyId);

    public decimal BuyToBase(decimal amount, long currencyId)
    {
        var rate = RateToBase(currencyId);
        var buffer = _rates[currencyId].BufferPct;
        return amount * rate * (1m + buffer / 100m);
    }

    public decimal FromBase(decimal baseAmount, long currencyId) => baseAmount / RateToBase(currencyId);
}
