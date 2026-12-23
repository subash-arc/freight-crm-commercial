// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Templates;

[CrmTable("CRM_TEMPLATE_CHARGE", "CRM_TEMPLATE_PKG", "TEMPLATE_CHARGE", Parent = "TEMPLATE_LEG_ID")]
public partial class TemplateCharge : AuditedEntity
{
    [CrmKey] public long? TemplateChargeId { get; set; }
    public long TemplateLegId { get; set; }
    public long QuoteTemplateId { get; set; }
    public int SeqNo { get; set; } = 1;
    public long ChargeCodeId { get; set; }
    [MaxLength(20), AllowedValues(null, "ORIGIN", "DESTINATION")] public string? ChargeSide { get; set; }
    [MaxLength(300)] public string? Description { get; set; }
    [MaxLength(30), AllowedValues(null, "PER_SHIPMENT", "PER_CONTAINER", "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", "PER_TRUCK", "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON", "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM")] public string? Basis { get; set; }
    [MaxLength(10), AllowedValues(null, "DAY", "WEEK", "MONTH", "ONCE")] public string? RatePeriod { get; set; }
    public long? EquipmentTypeId { get; set; }
    public decimal Quantity { get; set; } = 1;
    public decimal? BuyRate { get; set; }
    public long? BuyCurrencyId { get; set; }
    public decimal? BuyMinAmount { get; set; }
    public long? VendorId { get; set; }
    public decimal? SellRate { get; set; }
    public long? SellCurrencyId { get; set; }
    public decimal? SellMinAmount { get; set; }
    [MaxLength(20), AllowedValues(null, "MARGIN", "AT_COST", "DISBURSEMENT")] public string? BillingBehaviour { get; set; }
    [Required, MaxLength(20), AllowedValues("ITEMISED", "BUNDLED", "HIDDEN")] public string PriceDisplay { get; set; } = "ITEMISED";
    [MaxLength(50)] public string? BundleGroup { get; set; }
    [Required, MaxLength(20), AllowedValues("INCLUDED", "OPTIONAL", "SUBJECT_TO", "AT_ACTUALS")] public string ChargeStatus { get; set; } = "INCLUDED";
    [MaxLength(10), AllowedValues(null, "PREPAID", "COLLECT")] public string? FreightTerms { get; set; }
}
