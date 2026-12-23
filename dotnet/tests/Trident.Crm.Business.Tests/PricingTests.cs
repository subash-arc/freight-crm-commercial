using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Tests;

public class ChargeableWeightTests
{
    [Fact]
    public void Air_uses_volumetric_weight_when_higher_and_rounds_up_to_half_kg()
    {
        // 2 m³ at 1:6000 = 333.33 kg volumetric > 250 kg actual
        Assert.Equal(333.5m, ChargeableWeightCalculator.AirChargeableKg(250m, 2m));
    }

    [Fact]
    public void Air_uses_actual_weight_when_heavier()
    {
        Assert.Equal(500m, ChargeableWeightCalculator.AirChargeableKg(500m, 1m));
    }

    [Fact]
    public void Courier_divisor_5000_gives_more_volumetric_weight_than_air()
    {
        Assert.Equal(400m, ChargeableWeightCalculator.AirChargeableKg(100m, 2m, 5000m));
    }

    [Theory]
    [InlineData(3000, 2.5, 3.0)]   // weight decides
    [InlineData(800, 4.2, 4.2)]    // volume decides
    [InlineData(100, 0.3, 1.0)]    // minimum 1 W/M
    public void Lcl_revenue_tons_is_weight_or_measure(decimal kg, decimal cbm, decimal expected)
    {
        Assert.Equal(expected, ChargeableWeightCalculator.LclRevenueTons(kg, cbm));
    }

    [Fact]
    public void Line_volume_from_dimensions_times_packages()
    {
        // 120 × 100 × 150 cm = 1.8 m³ × 4 pallets
        Assert.Equal(7.2m, ChargeableWeightCalculator.LineVolumeCbm(null, 120, 100, 150, 4));
    }
}

public class ChargeUnitTests
{
    private static readonly EquipmentType[] Types =
    [
        new() { EquipmentTypeId = 1, EquipmentCode = "20GP", EquipmentClass = "CONTAINER" },
        new() { EquipmentTypeId = 2, EquipmentCode = "40HC", EquipmentClass = "CONTAINER" },
        new() { EquipmentTypeId = 3, EquipmentCode = "3T", EquipmentClass = "TRUCK" }
    ];
    private static readonly Dictionary<long, EquipmentType> ById = Types.ToDictionary(t => t.EquipmentTypeId!.Value);
    private static readonly LegEquipment[] TwoSizes =
        [new() { EquipmentTypeId = 1, Quantity = 3 }, new() { EquipmentTypeId = 2, Quantity = 2 }];

    private static decimal? Count(string basis, long? size, params LegEquipment[] leg) =>
        ChargeUnits.CountOnLeg(new QuoteCharge { Basis = basis, EquipmentTypeId = size }, leg, ById);

    [Fact]
    public void Each_container_size_counts_only_its_own_boxes()
    {
        Assert.Equal(3, Count("PER_CONTAINER", 1, TwoSizes));
        Assert.Equal(2, Count("PER_CONTAINER", 2, TwoSizes));
    }

    [Fact]
    public void Without_a_size_every_container_counts() => Assert.Equal(5, Count("PER_CONTAINER", null, TwoSizes));

    [Fact]
    public void A_size_that_is_not_on_the_leg_counts_zero() => Assert.Equal(0, Count("PER_CONTAINER", 2, TwoSizes[0]));

    [Fact]
    public void Typed_quantity_is_kept_when_the_leg_lists_no_such_equipment()
    {
        Assert.Null(Count("PER_TRUCK", 3, TwoSizes));
        Assert.Null(Count("PER_CONTAINER", 2));
    }

    [Theory]
    [InlineData("40hc", "40HC", "PER_CONTAINER")]
    [InlineData("3T", "3T", "PER_TRUCK")]
    [InlineData("kg", null, "PER_KG")]
    [InlineData("PER_BL", null, "PER_BL")]
    [InlineData("chargeable kg", null, "PER_CHARGEABLE_KG")]
    [InlineData("PCT_OF_VALUE", null, "PCT_OF_VALUE")]
    public void Rate_sheet_unit_is_a_size_or_a_basis(string uom, string? equipment, string basis) =>
        Assert.Equal((equipment, basis), ChargeUnits.Parse(uom, Types));

    [Fact]
    public void Unknown_unit_is_not_guessed() => Assert.Null(ChargeUnits.Parse("45XX", Types));
}

public class QuoteCalculatorTests
{
    private const long Aed = 1, Usd = 2, Eur = 3;

    private static FxTable Fx() => new(Aed, [(Usd, 3.6725m, 0m), (Eur, 4.0m, 1.5m)]);

    private static QuoteVersionBundle Bundle(params QuoteCharge[] charges)
    {
        var b = new QuoteVersionBundle
        {
            Version = new QuoteVersion { QuoteVersionId = 1, QuoteCurrencyId = Usd },
            Options = [new QuoteOption { QuoteOptionId = 10, OptionCode = "A", IsSelected = true, SortNo = 1 }],
            Legs =
            [
                new QuoteLeg { QuoteLegId = 100, QuoteOptionId = 10, ServiceTypeId = 1, SeqNo = 1 },  // ocean
                new QuoteLeg { QuoteLegId = 101, QuoteOptionId = 10, ServiceTypeId = 2, SeqNo = 2 }   // customs
            ]
        };
        b.Charges.AddRange(charges);
        return b;
    }

    private static QuoteCharge Line(long leg, string basis, decimal qty, decimal? buy, long buyCcy, decimal? sell, long sellCcy,
        string category = "FREIGHT", string status = "INCLUDED", bool passThrough = false, long? tax = null) => new()
    {
        QuoteLegId = leg, Basis = basis, Quantity = qty, BuyRate = buy, BuyCurrencyId = buyCcy, SellRate = sell,
        SellCurrencyId = sellCcy, ChargeCategory = category, ChargeStatus = status, IsPassThrough = passThrough, TaxCodeId = tax
    };

    [Fact]
    public void A_buy_rate_without_currency_is_refused_not_counted_as_free()
    {
        var line = Line(100, "PER_TRUCK", 3, 400, Aed, 500, Aed);
        line.Description = "Transport";
        line.BuyCurrencyId = null;
        var ex = Assert.Throws<BusinessRuleException>(() => QuoteCalculator.Calculate(Bundle(line), Fx(), new Dictionary<long, decimal>()));
        Assert.Equal("Transport: choose the buy currency for the buy rate.", ex.Message);
    }

    [Fact]
    public void A_line_without_buy_rate_needs_no_buy_currency()
    {
        var line = Line(100, "PER_TRUCK", 1, null, Aed, 500, Aed);
        line.BuyCurrencyId = null;
        QuoteCalculator.Calculate(Bundle(line), Fx(), new Dictionary<long, decimal>());
        Assert.Equal(0m, line.BuyAmountBase);
        Assert.Equal(500m, line.MarginBase);
    }

    [Fact]
    public void Prices_lines_converts_to_base_and_rolls_up()
    {
        var b = Bundle(
            Line(100, "PER_CONTAINER", 2, 1400, Usd, 1650, Usd),
            Line(101, "PER_BOE", 1, 0, Aed, 350, Aed, "CUSTOMS"));
        var r = QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());

        Assert.Equal(3300m, b.Charges[0].SellAmount);
        Assert.Equal(12119.25m, b.Charges[0].SellAmountBase);    // 3300 × 3.6725
        Assert.Equal(10283m, b.Charges[0].BuyAmountBase);        // 2800 × 3.6725
        Assert.Equal(12469.25m, b.Version.TotalSellBase);
        Assert.Equal(2186.25m, b.Version.MarginBase);
        Assert.Equal(3395.30m, b.Version.TotalSellQuoteCcy);     // back to USD
        Assert.Equal(2, r.Activities.Count);
    }

    [Fact]
    public void Pass_through_duty_is_excluded_from_margin_percent()
    {
        var b = Bundle(
            Line(101, "PER_BOE", 1, 0, Aed, 350, Aed, "CUSTOMS"),
            Line(101, "PCT_OF_VALUE", 100000, 5, Aed, 5, Aed, "PASS_THROUGH", passThrough: true));
        QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());

        Assert.Equal(5000m, b.Charges[1].SellAmount);        // 5% of 100,000
        Assert.Equal(5000m, b.Version.TotalPassThroughBase);
        Assert.Equal(350m, b.Version.MarginBase);
        Assert.Equal(100m, b.Version.MarginPct);             // 350 / 350, not 350 / 5,350
    }

    [Fact]
    public void Minimum_charge_applies()
    {
        Assert.Equal(75m, QuoteCalculator.LineAmount("PER_CHARGEABLE_KG", 20, 2.5m, 75m));
    }

    [Fact]
    public void Fx_buffer_raises_cost_of_volatile_currency()
    {
        var b = Bundle(Line(100, "PER_SHIPMENT", 1, 1000, Eur, 1100, Eur));
        QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());
        Assert.Equal(4060m, b.Charges[0].BuyAmountBase);   // 1000 × 4.0 × 1.015
        Assert.Equal(4400m, b.Charges[0].SellAmountBase);
    }

    [Fact]
    public void Optional_and_at_actuals_lines_are_priced_but_not_totalled()
    {
        var b = Bundle(
            Line(100, "PER_CONTAINER", 1, 100, Usd, 120, Usd),
            Line(101, "PER_CONTAINER", 1, 300, Aed, 300, Aed, "CUSTOMS", status: "AT_ACTUALS"));
        QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());
        Assert.Equal(300m, b.Charges[1].SellAmount);
        Assert.Equal(440.70m, b.Version.TotalSellBase);
    }

    [Fact]
    public void Vat_on_local_charges_reported_in_quote_currency()
    {
        var b = Bundle(Line(101, "PER_BOE", 1, 0, Aed, 367.25m, Aed, "CUSTOMS", tax: 7));
        QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal> { [7] = 5m });
        Assert.Equal(18.36m, b.Charges[0].TaxAmount);
        Assert.Equal(5.00m, b.Version.TotalTaxQuoteCcy);
    }

    [Fact]
    public void Missing_fx_rate_is_a_clear_error()
    {
        var b = Bundle(Line(100, "PER_SHIPMENT", 1, 100, 99, 120, Usd));
        var ex = Assert.Throws<Common.BusinessRuleException>(() => QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>()));
        Assert.Contains("No exchange rate", ex.Message);
    }

    /// <summary>The 12-month example of the design document.</summary>
    private static QuoteVersionBundle Contract(int? term = 12)
    {
        QuoteCharge Of(string basis, decimal qty, decimal sell, string? period, decimal? buy = null)
        {
            var c = Line(100, basis, qty, buy, Aed, sell, Aed, "OTHER", tax: 7);
            c.RatePeriod = period;
            return c;
        }
        var b = Bundle(Of("PER_PALLET", 500, 45, "MONTH", 40), Of("PER_PALLET", 400, 12, null), Of("PER_ORDER", 2000, 6, null),
            Of("LUMPSUM", 1, 1500, "MONTH"), Of("LUMPSUM", 1, 5000, "ONCE", 6000));
        b.Version.QuoteCurrencyId = Aed;
        b.Version.TermMonths = term;
        return b;
    }

    [Fact]
    public void A_contract_totals_the_months_and_adds_one_off_lines_once()
    {
        var b = Contract();
        var r = QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal> { [7] = 5m });

        Assert.Equal(22500m, b.Charges[0].SellAmount);       // a line holds one month
        Assert.Equal(40800m, b.Version.MonthlySellQuoteCcy);
        Assert.Equal(5000m, b.Version.OneOffSellQuoteCcy);
        Assert.Equal(494600m, b.Version.TotalSellQuoteCcy);
        Assert.Equal(494600m, b.Version.TotalSellBase);
        Assert.Equal(494600m, b.Legs[0].LegSellBase);
        Assert.Equal(24730m, b.Version.TotalTaxQuoteCcy);    // 5% of the whole term
        Assert.Equal(248600m, b.Version.MarginBase);         // 494,600 less 20,000 × 12 and 6,000
        Assert.Equal(248600m, r.Activities.Single().MarginBase);
        Assert.Equal(494600m, r.Activities.Single().SellBase);
    }

    [Theory]
    [InlineData("DAY", 3000)]        // 2 × 50 × 30
    [InlineData("WEEK", 433.33)]     // 2 × 50 × 52 / 12
    [InlineData("MONTH", 100)]
    [InlineData("ONCE", 100)]
    [InlineData(null, 100)]
    public void A_line_holds_the_amount_of_one_month(string? period, decimal expected)
    {
        var line = Line(100, "PER_PALLET", 2, null, Aed, 50, Aed);
        line.RatePeriod = period;
        var b = Bundle(line);
        b.Version.TermMonths = 6;
        QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());
        Assert.Equal(expected, line.SellAmount);
    }

    [Fact]
    public void The_minimum_applies_to_the_month_not_to_one_day()
    {
        Assert.Equal(3000m, QuoteCalculator.LineAmount("PER_PALLET", 2, 50, 500m, "DAY"));
        Assert.Equal(4000m, QuoteCalculator.LineAmount("PER_PALLET", 2, 50, 4000m, "DAY"));
    }

    [Fact]
    public void A_rate_per_month_without_a_term_is_refused()
    {
        var b = Contract(term: null);
        b.Charges[0].Description = "Storage";
        var ex = Assert.Throws<BusinessRuleException>(() => QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>()));
        Assert.Equal("Storage: a rate per month needs the contract term in months.", ex.Message);
    }

    [Fact]
    public void Without_a_term_there_are_no_monthly_figures_and_a_one_off_line_counts_once()
    {
        var line = Line(100, "LUMPSUM", 1, null, Aed, 367.25m, Aed);
        line.RatePeriod = "ONCE";
        var b = Bundle(line);
        b.Version.MonthlySellQuoteCcy = 1;                   // left over from a term that was removed
        QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());
        Assert.Null(b.Version.MonthlySellQuoteCcy);
        Assert.Null(b.Version.OneOffSellQuoteCcy);
        Assert.Equal(100m, b.Version.TotalSellQuoteCcy);
    }

    [Theory]
    [InlineData(12, 30, 86600)]      // setup 5,000 + the running month + one month of credit
    [InlineData(12, 0, 45800)]
    [InlineData(1, 90, 45800)]       // never more than the whole contract
    public void Credit_check_of_a_contract_uses_what_can_be_unpaid_at_one_time(int term, int creditDays, decimal expected)
    {
        var b = Contract(term);
        var r = QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());
        Assert.Equal(expected, QuoteCalculator.CreditExposure(b.Version.TotalSellBase!.Value, r, creditDays));
    }

    [Fact]
    public void Credit_check_of_a_single_job_uses_the_whole_quote()
    {
        var b = Bundle(Line(100, "PER_SHIPMENT", 1, 80, Aed, 100, Aed));
        var r = QuoteCalculator.Calculate(b, Fx(), new Dictionary<long, decimal>());
        Assert.Equal(100m, QuoteCalculator.CreditExposure(100m, r, 60));
    }
}
