// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Rates;

[CrmTable("CRM_VENDOR_RFQ_REPLY", "CRM_RATE_PKG", "VENDOR_RFQ_REPLY", Parent = "VENDOR_RFQ_ID", Deletable = true)]
public partial class VendorRfqReply : AuditedEntity
{
    [CrmKey] public long? VendorRfqReplyId { get; set; }
    public long VendorRfqId { get; set; }
    public long ChargeCodeId { get; set; }
    [MaxLength(20), AllowedValues("ORIGIN", "DESTINATION")] public string? ChargeSide { get; set; }
    [Required, MaxLength(30), AllowedValues("PER_SHIPMENT", "PER_CONTAINER", "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", "PER_TRUCK", "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON", "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM")] public string Basis { get; set; } = "";
    public long? EquipmentTypeId { get; set; }
    public decimal Rate { get; set; }
    public long CurrencyId { get; set; }
    public decimal? MinAmount { get; set; }
    public DateTime? ValidTo { get; set; }
    public int? TransitDays { get; set; }
    public bool IsSelected { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }
}
