// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_CHARGE", "CRM_QUOTE_PKG", "QUOTE_CHARGE", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class QuoteCharge : AuditedEntity
{
    [CrmKey] public long? QuoteChargeId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public int SeqNo { get; set; }
    public long ChargeCodeId { get; set; }
    [MaxLength(20), AllowedValues("ORIGIN", "DESTINATION")] public string? ChargeSide { get; set; }
    [MaxLength(300)] public string? Description { get; set; }
    [Required, MaxLength(30), AllowedValues("PER_SHIPMENT", "PER_CONTAINER", "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", "PER_TRUCK", "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON", "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM")] public string Basis { get; set; } = "";
    [MaxLength(10), AllowedValues(null, "DAY", "WEEK", "MONTH", "ONCE")] public string? RatePeriod { get; set; }
    public long? EquipmentTypeId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? BuyRate { get; set; }
    public long? BuyCurrencyId { get; set; }
    public decimal? BuyMinAmount { get; set; }
    public long? VendorId { get; set; }
    [MaxLength(20), AllowedValues("CONTRACT", "IMPORT_BATCH", "VENDOR_RFQ", "TARIFF", "MANUAL", "ESTIMATE")] public string? BuySource { get; set; }
    [MaxLength(100)] public string? BuySourceRef { get; set; }
    public decimal? SellRate { get; set; }
    public long SellCurrencyId { get; set; }
    public decimal? SellMinAmount { get; set; }
    [MaxLength(20), AllowedValues("CONTRACT", "TARIFF", "MARKUP", "MANUAL")] public string? SellSource { get; set; }
    [MaxLength(100)] public string? SellSourceRef { get; set; }
    public long? TaxCodeId { get; set; }
    [Required, MaxLength(20), AllowedValues("FREIGHT", "ORIGIN", "DESTINATION", "CUSTOMS", "SURCHARGE", "PASS_THROUGH", "DOCUMENT", "OTHER")] public string ChargeCategory { get; set; } = "";
    [Required, MaxLength(20), AllowedValues("MARGIN", "AT_COST", "DISBURSEMENT")] public string BillingBehaviour { get; set; } = "MARGIN";
    public bool IsPassThrough { get; set; }
    [Required, MaxLength(20), AllowedValues("ITEMISED", "BUNDLED", "HIDDEN")] public string PriceDisplay { get; set; } = "ITEMISED";
    [MaxLength(50)] public string? BundleGroup { get; set; }
    [Required, MaxLength(20), AllowedValues("INCLUDED", "OPTIONAL", "SUBJECT_TO", "AT_ACTUALS")] public string ChargeStatus { get; set; } = "INCLUDED";
    [MaxLength(10), AllowedValues("PREPAID", "COLLECT")] public string? FreightTerms { get; set; }
    public decimal? BuyAmount { get; set; }
    public decimal? SellAmount { get; set; }
    public decimal? BuyAmountBase { get; set; }
    public decimal? SellAmountBase { get; set; }
    public decimal? TaxAmount { get; set; }
    public decimal? MarginBase { get; set; }
}
