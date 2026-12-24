using Trident.Crm.Business.Common;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Business.Tests;

public class QuoteTemplateTests
{
    private const long Uae = 1, Ksa = 2, Aed = 10, Usd = 11, Fcl = 100, Customs = 101, Road = 102;
    private static readonly Dictionary<long, string> Codes = new() { [Fcl] = "OCEAN_FCL", [Customs] = "CUSTOMS", [Road] = "ROAD_FTL" };
    private static readonly Dictionary<long, string> Library = new() { [7] = "Standard wording" };

    private static CurrentUser User(long id, int rank, long entity = Uae) => new()
    {
        UserId = id, LegalEntityId = entity, Roles = [new UserRoleGrant(1, "R", rank, rank >= 2, true, entity)],
        Permissions =
        [
            new PermissionGrant(AppFunctions.Template, entity, true, true, true, false),
            new PermissionGrant(AppFunctions.TemplateStandard, entity, false, false, rank >= 2, false)
        ]
    };

    private static (QuoteHeader, QuoteVersionBundle) Quote() => (
        new QuoteHeader { LegalEntityId = Uae, CustomerId = 55, Direction = "IMPORT" },
        new QuoteVersionBundle
        {
            Version = new QuoteVersion { QuoteCurrencyId = Aed, ValidFrom = new(2026, 12, 1), ValidTo = new(2026, 12, 15), PaymentTermsDays = 45 },
            Options = [new() { QuoteOptionId = 1, SortNo = 1 }, new() { QuoteOptionId = 2, SortNo = 2, IsSelected = true }],
            Cargo = [new() { Commodity = "Tiles", GrossWeightKg = 900 }],
            Legs =
            [
                new() { QuoteLegId = 20, QuoteOptionId = 1, SeqNo = 1, ServiceTypeId = Road },
                new() { QuoteLegId = 31, QuoteOptionId = 2, SeqNo = 5, ServiceTypeId = Customs, ParentLegId = 30, DeliveryAddress = "Customer yard" },
                new() { QuoteLegId = 30, QuoteOptionId = 2, SeqNo = 2, ServiceTypeId = Fcl }
            ],
            Customs = [new() { QuoteLegId = 31, DeclarationType = "IMPORT", CustomerImporterCode = "IMP-1", ClearingMode = "SEA", HsLineCount = 4 }],
            Equipment = [new() { QuoteLegId = 30, EquipmentTypeId = 3, Quantity = 2 }],
            Charges =
            [
                new() { QuoteLegId = 30, SeqNo = 1, ChargeCodeId = 1, Basis = "PER_CONTAINER", Quantity = 2, BuyRate = 1400, BuyCurrencyId = Usd, SellRate = 1650, SellCurrencyId = Usd, ChargeCategory = "FREIGHT" },
                new() { QuoteLegId = 30, SeqNo = 2, ChargeCodeId = 2, Basis = "PER_KG", Quantity = 900, SellRate = 2, SellCurrencyId = Aed, ChargeCategory = "DESTINATION" }
            ],
            Terms = [new() { TermTemplateId = 7, TermText = "Standard wording" }, new() { TermTemplateId = 7, TermText = "Edited wording" }]
        });

    private static TemplateBundle From(string prices = TemplatePrices.ExceptFreight, bool own = false)
    {
        var (h, b) = Quote();
        return QuoteTemplates.FromVersion(h, b, new() { TemplateName = "T", Prices = prices, ForThisCustomer = own }, Library, Codes);
    }

    [Fact]
    public void Keeps_the_selected_option_in_order_with_its_links()
    {
        var t = From();
        Assert.Equal([Fcl, Customs], t.Legs.Select(l => l.Leg.ServiceTypeId));
        Assert.Equal(1, t.Legs[1].Leg.ServesSeqNo);
        Assert.Equal("OCEAN_FCL+CUSTOMS", t.Template.ServiceScope);
        Assert.Equal(14, t.Template.ValidityDays);
        Assert.Equal(2, t.Legs[0].Equipment.Single().Quantity);
    }

    [Fact]
    public void Leaves_customer_and_shipment_data_behind()
    {
        var t = From();
        Assert.Null(t.Template.CustomerId);
        Assert.Null(t.Template.PaymentTermsDays);
        Assert.Null(t.Legs[1].Leg.DeliveryAddress);
        Assert.DoesNotContain("IMP-1", t.Legs[1].Leg.DetailJson);
        Assert.DoesNotContain("hsLineCount", t.Legs[1].Leg.DetailJson);
        Assert.Contains("\"clearingMode\":\"SEA\"", t.Legs[1].Leg.DetailJson);
        Assert.Equal(1, t.Legs[0].Charges[1].Quantity); // was 900 kg
        Assert.Equal(2, t.Legs[0].Charges[0].Quantity);
    }

    [Fact]
    public void Keeps_customer_data_when_the_template_is_for_that_customer()
    {
        var t = From(own: true);
        Assert.Equal(55, t.Template.CustomerId);
        Assert.Equal(45, t.Template.PaymentTermsDays);
        Assert.Equal("Customer yard", t.Legs[1].Leg.DeliveryAddress);
        Assert.Contains("IMP-1", t.Legs[1].Leg.DetailJson);
    }

    [Theory]
    [InlineData(TemplatePrices.All, 1650, 2)]
    [InlineData(TemplatePrices.ExceptFreight, null, 2)]
    [InlineData(TemplatePrices.None, null, null)]
    public void Keeps_only_the_prices_asked_for(string prices, int? freight, int? handling)
    {
        var c = From(prices).Legs[0].Charges;
        Assert.Equal(freight, (int?)c[0].SellRate);
        Assert.Equal(freight is null, c[0].BuyRate is null);
        Assert.Equal(handling, (int?)c[1].SellRate);
        Assert.Equal(Usd, c[0].SellCurrencyId); // differs from the quote currency, so it is kept
        Assert.Equal(handling is null ? null : Aed, c[1].SellCurrencyId);
    }

    [Fact]
    public void Unchanged_library_terms_stay_linked_and_edited_ones_keep_their_text() =>
        Assert.Equal([null, "Edited wording"], From().Terms.Select(t => t.TermText));

    [Fact]
    public void Template_prices_become_manual_rates_so_approval_rules_apply()
    {
        var c = QuoteTemplates.ToCharge(From(TemplatePrices.All).Legs[0].Charges[0], "T", 1, 1, Aed);
        Assert.Equal(("MANUAL", "Template: T"), (c.BuySource, c.BuySourceRef));
        Assert.Null(QuoteTemplates.ToCharge(From(TemplatePrices.None).Legs[0].Charges[0], "T", 1, 1, Aed).BuySource);
        Assert.Equal(Aed, QuoteTemplates.ToCharge(new TemplateCharge(), "T", 1, 1, Aed).SellCurrencyId);
    }

    [Fact]
    public void Who_sees_and_edits_a_template()
    {
        var clerk = User(1, 1); var other = User(2, 1); var sup = User(3, 2); var ksaSup = User(4, 2, Ksa);
        var standard = new QuoteTemplate { TemplateScope = TemplateScope.Standard, LegalEntityId = Uae };
        var shared = new QuoteTemplate { TemplateScope = TemplateScope.Standard };
        var mine = new QuoteTemplate { TemplateScope = TemplateScope.Custom, OwnerUserId = 1, LegalEntityId = Uae };

        Assert.True(QuoteTemplates.CanSee(standard, clerk));
        Assert.False(QuoteTemplates.CanEdit(standard, clerk));
        Assert.True(QuoteTemplates.CanEdit(standard, sup));
        Assert.False(QuoteTemplates.CanSee(standard, ksaSup));
        Assert.True(QuoteTemplates.CanSee(shared, ksaSup));
        Assert.True(QuoteTemplates.CanEdit(mine, clerk));
        Assert.False(QuoteTemplates.CanSee(mine, other));
        Assert.True(QuoteTemplates.CanSee(mine, sup));
    }

    [Fact]
    public void Normalise_renumbers_legs_and_moves_links_along()
    {
        var b = new TemplateBundle
        {
            Legs =
            [
                new() { Leg = new() { SeqNo = 3, ServiceTypeId = Customs, ServesSeqNo = 7 } },
                new() { Leg = new() { SeqNo = 7, ServiceTypeId = Fcl, ServesSeqNo = 5 } } // leg 5 was removed
            ]
        };
        QuoteTemplates.Normalise(b, Codes);
        Assert.Equal([1, 2], b.Legs.Select(l => l.Leg.SeqNo));
        Assert.Equal([2, null], b.Legs.Select(l => l.Leg.ServesSeqNo));
    }

    [Fact]
    public void Saving_without_cost_access_keeps_the_stored_costs()
    {
        TemplateBundle With(params TemplateCharge[] c) => new() { Legs = [new() { Charges = [.. c] }] };
        var stored = With(new() { TemplateChargeId = 1, ChargeCodeId = 5, BuyRate = 100, BuyCurrencyId = Aed },
                          new() { TemplateChargeId = 2, ChargeCodeId = 6, BuyRate = 200 });
        var saved = With(new() { TemplateChargeId = 1, ChargeCodeId = 5, SellRate = 150 },
                         new() { TemplateChargeId = 2, ChargeCodeId = 9 }, new() { ChargeCodeId = 5, BuyRate = 1 });
        QuoteTemplates.RestoreBuySide(saved, stored);
        Assert.Equal([100, null, null], saved.Legs[0].Charges.Select(c => c.BuyRate));
    }

    [Fact]
    public void Detail_json_round_trips_and_ignores_fields_a_template_may_not_set()
    {
        var st = new ServiceType { ModeGroup = "OCEAN" };
        var json = LegDetails.ToTemplateJson(new LegOcean { QuoteLegId = 9, FreeDaysDetention = 14, SailingFrequency = "Weekly", RevenueTons = 5 }, false);
        var row = (LegOcean)LegDetails.For(st, 1, 2, "IMPORT")!;
        LegDetails.ApplyTemplateJson(row, json);
        LegDetails.ApplyTemplateJson(row, """{"quoteLegId":99,"rowVersion":4,"revenueTons":7,"unknown":1}""");
        Assert.Equal((1L, 14, "Weekly", null, null), (row.QuoteLegId, row.FreeDaysDetention, row.SailingFrequency, row.RevenueTons, row.RowVersion));
        Assert.Throws<BusinessRuleException>(() => LegDetails.ApplyTemplateJson(row, """{"freeDaysDetention":"many"}"""));
        Assert.Throws<BusinessRuleException>(() => LegDetails.ApplyTemplateJson(row, "not json"));
    }

    [Fact]
    public void A_contract_keeps_its_term_periods_quantities_and_warehouse_details()
    {
        var (h, b) = Quote();
        b.Version.TermMonths = 12;
        b.Charges[1].RatePeriod = "MONTH";
        b.Warehouse = [new() { QuoteLegId = 30, StorageType = "TEMP_CONTROLLED", PalletPositions = 500 }];
        var t = QuoteTemplates.FromVersion(h, b, new() { TemplateName = "T", Prices = TemplatePrices.All }, Library, Codes);

        Assert.Equal(12, t.Template.TermMonths);
        var line = t.Legs[0].Charges[1];
        Assert.Equal(("MONTH", 900m), (line.RatePeriod, line.Quantity));
        Assert.Equal("MONTH", QuoteTemplates.ToCharge(line, "T", 1, 1, Aed).RatePeriod);
        var copy = new LegWarehouse();
        LegDetails.ApplyTemplateJson(copy, t.Legs[0].Leg.DetailJson);
        Assert.Equal(("TEMP_CONTROLLED", 500), (copy.StorageType, copy.PalletPositions));
    }

    [Fact]
    public void Delivery_details_reach_the_template_and_the_new_quote()
    {
        var json = LegDetails.ToTemplateJson(
            new LegCourier { ProductType = "PARCEL", DeliverySpeed = "SAME_DAY", IncludedWeightKg = 5, AttemptsIncluded = 2, CashOnDelivery = true }, false);
        var copy = new LegCourier();
        LegDetails.ApplyTemplateJson(copy, json);
        Assert.Equal(("SAME_DAY", 5m, 2, true), (copy.DeliverySpeed, copy.IncludedWeightKg, copy.AttemptsIncluded, copy.CashOnDelivery));
    }
}
