// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_LEG", "CRM_QUOTE_PKG", "QUOTE_LEG", Parent = "QUOTE_VERSION_ID", Deletable = true)]
public partial class QuoteLeg : AuditedEntity
{
    [CrmKey] public long? QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public long QuoteOptionId { get; set; }
    public int SeqNo { get; set; }
    public long ServiceTypeId { get; set; }
    public long? ParentLegId { get; set; }
    public long? OriginLocationId { get; set; }
    public long? DestinationLocationId { get; set; }
    [MaxLength(500)] public string? PickupAddress { get; set; }
    [MaxLength(500)] public string? DeliveryAddress { get; set; }
    [MaxLength(20), AllowedValues("ORIGIN", "MAIN", "DESTINATION")] public string? ResponsibilitySide { get; set; }
    public long? LegCountryId { get; set; }
    public long? LegBranchId { get; set; }
    public int? EstTransitDays { get; set; }
    public long? PreferredVendorId { get; set; }
    public decimal? ChargeableQty { get; set; }
    [MaxLength(20), AllowedValues("KG", "CBM", "WM", "CONTAINER", "TRUCK", "SHIPMENT")] public string? ChargeableUom { get; set; }
    public bool IssueHouseDoc { get; set; }
    [MaxLength(10), AllowedValues("HBL", "HAWB", "FCR", "CMR", "CIM", "SMGS")] public string? HouseDocType { get; set; }
    [MaxLength(10), AllowedValues("MBL", "MAWB")] public string? MasterDocType { get; set; }
    [MaxLength(10), AllowedValues("DIRECT", "CONSOL")] public string? ConsolidationType { get; set; }
    public decimal? LegBuyBase { get; set; }
    public decimal? LegSellBase { get; set; }
    [MaxLength(1000)] public string? Remarks { get; set; }
    /// <summary>The department that approves this service; empty = the usual one for the service.</summary>
    public long? DepartmentId { get; set; }
}
