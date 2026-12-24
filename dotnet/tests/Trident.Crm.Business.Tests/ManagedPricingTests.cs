using Trident.Crm.Business.Approval;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Business.Tests;

public class ManagedPricingTests
{
    private const long Aed = 1, Eur = 3, Storage = 11, Transport = 12, Fee = 20;
    private static readonly HashSet<long> ProviderCosts = [Storage, Transport];
    private static readonly QuotationTypeSetup Managed = new(new QuotationType { QuotationTypeId = 5, TypeName = "Managed logistics (4PL)" }, [],
        [new() { ChargeCodeId = Fee }, new() { ChargeCodeId = Storage, IsProviderCost = true }, new() { ChargeCodeId = Transport, IsProviderCost = true }]);
    private static readonly QuotationTypeSetup Warehousing = new(new QuotationType { QuotationTypeId = 3, TypeName = "Warehousing (3PL)" }, [], [new() { ChargeCodeId = Storage }]);

    // the euro has a 1.5% buffer on costs
    private static FxTable Fx() => new(Aed, [(Eur, 4.0m, 1.5m)]);

    private static QuoteCharge Line(long code, string basis, decimal qty, decimal? buy, decimal? sell, string? period = null, long leg = 100, long currency = Aed) => new()
    {
        QuoteLegId = leg, ChargeCodeId = code, Basis = basis, Quantity = qty, BuyRate = buy, BuyCurrencyId = buy is null ? null : currency,
        SellRate = sell, SellCurrencyId = Aed, ChargeCategory = "OTHER", ChargeStatus = "INCLUDED", RatePeriod = period
    };

    private static QuoteVersionBundle Bundle(string model, int? term, params QuoteCharge[] charges)
    {
        var b = new QuoteVersionBundle
        {
            Version = new QuoteVersion { QuoteVersionId = 1, QuoteCurrencyId = Aed, TermMonths = term, PriceModel = model },
            Options = [new QuoteOption { QuoteOptionId = 10, OptionCode = "A", IsSelected = true, SortNo = 1 }, new QuoteOption { QuoteOptionId = 11, OptionCode = "B", SortNo = 2 }],
            Legs = [new QuoteLeg { QuoteLegId = 100, QuoteOptionId = 10, ServiceTypeId = 1, SeqNo = 1 }, new QuoteLeg { QuoteLegId = 200, QuoteOptionId = 11, ServiceTypeId = 1, SeqNo = 1 }]
        };
        b.Charges.AddRange(charges);
        return b;
    }

    private static QuoteCalculationResult Price(QuoteVersionBundle b)
    {
        ManagedPricing.Apply(b, Fx(), ProviderCosts);
        return QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>(), ProviderCosts);
    }

    /// <summary>40,000 a month of provider costs, 3,000 a month plus 5% for management, 5,000 for the setup.</summary>
    private static QuoteVersionBundle OpenBook() => Bundle(PriceModel.OpenBook, 12,
        Line(Fee, "LUMPSUM", 1, null, 3000, "MONTH"), Line(Fee, "PCT_OF_FREIGHT", 1, null, 5), Line(Fee, "LUMPSUM", 1, null, 5000, "ONCE"),
        Line(Storage, "PER_PALLET", 600, 40, null, "MONTH"), Line(Transport, "PER_TRUCK", 40, 400, 999));

    [Fact]
    public void Open_book_sells_provider_costs_at_cost_and_earns_on_the_fee()
    {
        var b = OpenBook();
        var r = Price(b);

        Assert.Equal((400m, true, BillingBehaviour.AtCost), (b.Charges[4].SellRate, b.Charges[4].IsPassThrough, b.Charges[4].BillingBehaviour));
        Assert.Equal(40000m, b.Charges[1].Quantity);
        Assert.Equal(45000m, b.Version.MonthlySellQuoteCcy);
        Assert.Equal(5000m, b.Version.OneOffSellQuoteCcy);
        Assert.Equal(545000m, b.Version.TotalSellQuoteCcy);
        Assert.Equal(480000m, b.Version.TotalPassThroughBase);
        Assert.Equal(65000m, b.Version.MarginBase);
        Assert.Equal(65000m, r.Activities.Single().SellBase);
    }

    [Fact]
    public void The_credit_check_counts_provider_costs_the_customer_owes_us()
    {
        var r = Price(OpenBook());
        Assert.Equal(545000m, r.OwedSellBase);
        Assert.Equal(95000m, QuoteCalculator.CreditExposure(r, 30)); // setup, the running month and one month of credit

        var duty = Line(99, "LUMPSUM", 1, 1000, 1000);
        duty.IsPassThrough = true;
        Assert.Equal(100m, Price(Bundle(PriceModel.OpenBook, null, Line(Fee, "LUMPSUM", 1, null, 100), duty)).OwedSellBase);
    }

    [Fact]
    public void Pricing_twice_gives_the_same_result()
    {
        var b = OpenBook();
        Price(b);
        Price(b);
        Assert.Equal(545000m, b.Version.TotalSellQuoteCcy);
    }

    [Fact]
    public void A_fee_covers_the_included_costs_of_its_own_option_and_period()
    {
        var optional = Line(Storage, "PER_PALLET", 1, 700, null);
        optional.ChargeStatus = "OPTIONAL";
        var b = Bundle(PriceModel.OpenBook, 12, Line(Fee, "PCT_OF_FREIGHT", 1, null, 10), Line(Fee, "PCT_OF_FREIGHT", 1, null, 10, "ONCE"),
            Line(Storage, "PER_PALLET", 2, 50, null, "DAY"), Line(Transport, "PER_TRUCK", 1, 800, null, "ONCE"), optional, Line(Transport, "PER_TRUCK", 1, 9000, null, leg: 200));
        Price(b);
        Assert.Equal((3000m, 800m), (b.Charges[0].Quantity, b.Charges[1].Quantity)); // 2 × 50 × 30 days

        var job = Bundle(PriceModel.OpenBook, null, Line(Fee, "PCT_OF_FREIGHT", 1, null, 10), Line(Transport, "PER_TRUCK", 1, 800, null, "ONCE"), Line(Storage, "PER_PALLET", 2, 50, null));
        Price(job);
        Assert.Equal(900m, job.Charges[0].Quantity);
    }

    [Fact]
    public void A_cost_in_another_currency_is_passed_on_in_that_currency()
    {
        var b = Bundle(PriceModel.OpenBook, null, Line(Fee, "PCT_OF_FREIGHT", 1, null, 10), Line(Transport, "PER_TRUCK", 1, 100, null, currency: Eur));
        b.Charges[1].BuyMinAmount = 250;
        Price(b);
        Assert.Equal((Eur, 250m), (b.Charges[1].SellCurrencyId, b.Charges[1].SellAmount));
        Assert.Equal(1000m, b.Charges[0].Quantity);
        Assert.Equal(1100m, b.Version.TotalSellQuoteCcy);
    }

    [Fact]
    public void Fixed_price_keeps_the_sell_rate_and_counts_the_margin()
    {
        var b = Bundle(PriceModel.OpenBook, 12, Line(Storage, "PER_PALLET", 100, 40, null, "MONTH"));
        Price(b);
        b.Version.PriceModel = PriceModel.FixedPrice;
        Price(b);
        Assert.Equal((0m, 0m, BillingBehaviour.Margin), (b.Version.MarginBase, b.Version.TotalPassThroughBase, b.Charges[0].BillingBehaviour));
        Assert.Equal(0m, b.Version.MarginPct); // sold at cost at a fixed price is a 0% deal, so it goes to approval

        b.Charges[0].SellRate = 50;
        Price(b);
        Assert.Equal((12000m, 20m), (b.Version.MarginBase, b.Version.MarginPct));
    }

    [Theory]
    [InlineData(PriceModel.FixedPrice, Fee, null, null, "needs the open-book price model")]
    [InlineData(PriceModel.OpenBook, Storage, null, null, "only the management fee")]
    [InlineData(PriceModel.OpenBook, Fee, "DAY", null, "per month or once")]
    [InlineData(PriceModel.OpenBook, Fee, null, 3, "has no buy rate")]
    public void A_fee_on_provider_costs_that_makes_no_sense_is_refused(string model, long code, string? period, int? buy, string message)
    {
        var b = Bundle(model, 12, Line(code, "PCT_OF_FREIGHT", 1, buy, 5, period));
        Assert.Contains(message, Assert.Throws<BusinessRuleException>(() => Price(b)).Message);
    }

    [Fact]
    public void Open_book_needs_the_providers_rate()
    {
        var b = Bundle(PriceModel.OpenBook, 12, Line(Storage, "PER_PALLET", 10, null, 50));
        Assert.Contains("enter the provider's rate", Assert.Throws<BusinessRuleException>(() => Price(b)).Message);
        b.Charges[0].SellRate = null;
        Price(b);
        Assert.Equal(0m, b.Version.TotalSellBase);
    }

    [Fact]
    public void Other_types_have_no_price_model_and_keep_their_percentage_lines()
    {
        var v = new QuoteVersion { PriceModel = PriceModel.OpenBook, ManagementScope = "All" };
        Managed.Clean(v);
        Assert.Equal((PriceModel.OpenBook, "All"), (v.PriceModel, v.ManagementScope));
        Warehousing.Clean(v);
        Assert.Equal((null, null), (v.PriceModel, v.ManagementScope));

        var t = new QuoteTemplate();
        Managed.Clean(t);
        Assert.Equal(PriceModel.OpenBook, t.PriceModel); // open book unless chosen otherwise

        var b = Bundle(null!, null, Line(Fee, "PCT_OF_FREIGHT", 777, 2, 5));
        ManagedPricing.Apply(b, Fx(), Warehousing.ProviderCosts);
        Assert.Equal((777m, 5m), (b.Charges[0].Quantity, b.Charges[0].SellRate));
    }

    [Fact]
    public void A_template_keeps_the_price_model_but_not_the_customers_spend_or_scope()
    {
        var b = OpenBook();
        b.Version.ManagementScope = "Warehouse and delivery in Dubai";
        Price(b);
        var h = new QuoteHeader { LegalEntityId = 1, CustomerId = 5, QuotationTypeId = 5, Direction = "DOMESTIC", QuoteType = "SPOT" };
        TemplateBundle Save(bool own) => QuoteTemplates.FromVersion(h, b, new() { TemplateName = "T", Prices = TemplatePrices.All, ForThisCustomer = own },
            new Dictionary<long, string>(), new Dictionary<long, string>());

        Assert.Equal((PriceModel.OpenBook, null), (Save(false).Template.PriceModel, Save(false).Template.ManagementScope));
        Assert.Equal(b.Version.ManagementScope, Save(true).Template.ManagementScope);
        Assert.Equal(1m, Save(true).Legs[0].Charges.Single(c => c.Basis == "PCT_OF_FREIGHT").Quantity);
    }

    [Fact]
    public void An_approver_reads_what_is_passed_on_at_cost()
    {
        var b = OpenBook();
        b.Legs.RemoveAt(1);
        Price(b);
        var share = DepartmentRouting.Split(b, 10, 1, 5, [new Department { DepartmentId = 6, DepartmentName = "Warehousing", IsActive = true }],
            [new DepartmentService { DepartmentId = 6, ServiceTypeId = 1 }], new Dictionary<long, string> { [1] = "Warehousing by provider" }).Single();
        Assert.Equal("1. Warehousing by provider (provider costs of 480,000.00 passed on at cost)", share.ScopeText);
        Assert.Equal((65000m, 65000m), (share.SellBase, share.MarginBase));
    }
}
