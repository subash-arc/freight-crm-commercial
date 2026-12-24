using Trident.Crm.Business.Approval;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Business.Tests;

public class QuotationTypeTests
{
    private const long Uae = 1, Ksa = 2, FreightType = 1, LocalType = 2;
    private static readonly ServiceType Truck = new() { ServiceTypeId = 40, ServiceCode = "ROAD_FTL", ServiceName = "Road FTL" };
    private static readonly ServiceType Air = new() { ServiceTypeId = 10, ServiceCode = "AIR", ServiceName = "Air freight" };
    private static readonly ChargeCode Handling = new() { ChargeCodeId = 5, ChargeName = "Handling" };
    private static readonly ChargeCode Terminal = new() { ChargeCodeId = 6, ChargeName = "Terminal handling" };

    private static readonly QuotationTypeSetup Freight =
        new(new QuotationType { QuotationTypeId = FreightType, TypeName = "Freight and customs", IsFreight = true }, [], []);
    private static readonly QuotationTypeSetup Local = new(
        new QuotationType { QuotationTypeId = LocalType, TypeName = "Local transport" },
        [new() { ServiceTypeId = 40, DisplayName = "Full vehicle" }],
        [new() { ChargeCodeId = 5, DisplayName = "Loading and unloading", DefaultBasis = "PER_HOUR" }]);

    [Fact]
    public void A_type_without_a_list_offers_everything_under_standard_names()
    {
        Freight.EnsureOffers(Air);
        Freight.EnsureOffers(Terminal);
        Assert.Equal("Road FTL", Freight.NameOf(Truck));
        Assert.Null(Freight.BasisFor(5));
    }

    [Fact]
    public void A_type_with_a_list_offers_only_that_under_its_own_names()
    {
        Local.EnsureOffers(Truck);
        Local.EnsureOffers(Handling);
        Assert.Equal("Full vehicle", Local.NameOf(Truck));
        Assert.Equal("PER_HOUR", Local.BasisFor(5));
        Assert.Contains("Local transport", Assert.Throws<BusinessRuleException>(() => Local.EnsureOffers(Air)).Message);
        Assert.Throws<BusinessRuleException>(() => Local.EnsureOffers(Terminal));
    }

    [Fact]
    public void Only_freight_keeps_direction_incoterm_and_parties()
    {
        QuoteVersion Version() => new() { IncotermId = 3, IncotermPlace = "Jebel Ali", ShipperId = 7, ConsigneeId = 8, NotifyPartyId = 9, PaymentTermsDays = 30 };
        var (freight, local) = (Version(), Version());
        Freight.Clean(freight);
        Local.Clean(local);
        Assert.Equal((3, 7), (freight.IncotermId, freight.ShipperId));
        Assert.Null(local.IncotermId ?? local.ShipperId ?? local.ConsigneeId ?? local.NotifyPartyId);
        Assert.Null(local.IncotermPlace);
        Assert.Equal(30, local.PaymentTermsDays);

        Assert.Equal("IMPORT", Freight.DirectionFor("IMPORT"));
        Assert.Equal("DOMESTIC", Local.DirectionFor("IMPORT"));

        var template = new QuoteTemplate { Direction = "EXPORT", IncotermId = 3 };
        Local.Clean(template);
        Assert.Equal("DOMESTIC", template.Direction);
        Assert.Null(template.IncotermId);
    }

    [Theory]
    [InlineData("COURIER", "DOMESTIC", null, null, TaxResolver.Local)]
    [InlineData("COURIER", "DOMESTIC", Uae, Uae, TaxResolver.Local)]
    [InlineData("RAIL", "DOMESTIC", null, null, TaxResolver.Local)]
    [InlineData("ROAD", "DOMESTIC", null, null, TaxResolver.Local)]
    [InlineData("ROAD", "DOMESTIC", Uae, Ksa, TaxResolver.International)]
    [InlineData("COURIER", "EXPORT", null, null, TaxResolver.International)]
    [InlineData("AIR", "IMPORT", null, null, TaxResolver.International)]
    [InlineData("ROAD", "IMPORT", null, null, TaxResolver.Local)]
    public void Work_inside_the_country_is_a_local_supply(string mode, string direction, long? from, long? to, string expected) =>
        Assert.Equal(expected, TaxResolver.PlaceOfSupply(mode, direction, from, to));

    [Fact]
    public void The_margin_policy_of_the_quotation_type_comes_first()
    {
        MarginPolicy Policy(long? type, string quoteType, decimal target) => new()
        {
            LegalEntityId = Uae, ServiceTypeId = 40, QuotationTypeId = type, QuoteType = quoteType, TargetMarginPct = target,
            ValidFrom = new(2026, 1, 1), IsActive = true
        };
        MarginPolicy[] policies = [Policy(null, "SPOT", 5), Policy(LocalType, "ANY", 12)];
        ApprovalContext Ctx(long type) => new() { AsOf = new(2026, 12, 24), LegalEntityId = Uae, QuoteType = "SPOT", QuotationTypeId = type, Activities = [] };

        Assert.Equal(12, ApprovalEngine.PolicyFor(40, Ctx(LocalType), policies)!.TargetMarginPct);
        Assert.Equal(5, ApprovalEngine.PolicyFor(40, Ctx(FreightType), policies)!.TargetMarginPct);
    }

    [Theory]
    [InlineData("hour", "PER_HOUR")]
    [InlineData("PER_DROP", "PER_DROP")]
    [InlineData("SQM", "PER_SQM")]
    public void New_units_are_read_from_rate_sheets(string text, string basis) =>
        Assert.Equal(basis, ChargeUnits.Parse(text, [])!.Value.Basis);

    [Fact]
    public void Only_types_other_than_freight_have_a_contract_term_and_rate_periods()
    {
        var v = new QuoteVersion { TermMonths = 12 };
        Local.Clean(v);
        Assert.Equal(12, v.TermMonths);
        Assert.Equal("MONTH", Local.PeriodFor("MONTH"));
        Freight.Clean(v);
        Assert.Null(v.TermMonths);
        Assert.Null(Freight.PeriodFor("MONTH"));
    }
}
