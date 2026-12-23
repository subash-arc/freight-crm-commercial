// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Templates;

[CrmTable("CRM_TEMPLATE_LEG", "CRM_TEMPLATE_PKG", "TEMPLATE_LEG", Parent = "QUOTE_TEMPLATE_ID")]
public partial class TemplateLeg : AuditedEntity
{
    [CrmKey] public long? TemplateLegId { get; set; }
    public long QuoteTemplateId { get; set; }
    public int SeqNo { get; set; }
    public long ServiceTypeId { get; set; }
    public int? ServesSeqNo { get; set; }
    public long? OriginLocationId { get; set; }
    public long? DestinationLocationId { get; set; }
    [MaxLength(500)] public string? PickupAddress { get; set; }
    [MaxLength(500)] public string? DeliveryAddress { get; set; }
    [MaxLength(20), AllowedValues(null, "ORIGIN", "MAIN", "DESTINATION")] public string? ResponsibilitySide { get; set; }
    public int? EstTransitDays { get; set; }
    public long? PreferredVendorId { get; set; }
    public bool IssueHouseDoc { get; set; }
    [MaxLength(10), AllowedValues(null, "HBL", "HAWB", "FCR", "CMR", "CIM", "SMGS")] public string? HouseDocType { get; set; }
    [MaxLength(10), AllowedValues(null, "MBL", "MAWB")] public string? MasterDocType { get; set; }
    [MaxLength(10), AllowedValues(null, "DIRECT", "CONSOL")] public string? ConsolidationType { get; set; }
    [Clob] public string? DetailJson { get; set; }
    [MaxLength(1000)] public string? Remarks { get; set; }
}
