// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_QUOTATION_TYPE_CHARGE", "CRM_MASTER_PKG", "QUOTATION_TYPE_CHARGE", Parent = "QUOTATION_TYPE_ID", Deletable = true)]
public partial class QuotationTypeCharge : AuditedEntity
{
    [CrmKey] public long? QuotationTypeChargeId { get; set; }
    public long QuotationTypeId { get; set; }
    public long ChargeCodeId { get; set; }
    [MaxLength(150)] public string? DisplayName { get; set; }
    [MaxLength(30), AllowedValues("PER_SHIPMENT", "PER_CONTAINER", "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", "PER_TRUCK", "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON", "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM")] public string? DefaultBasis { get; set; }
    public bool IsProviderCost { get; set; }
    public int SortNo { get; set; }
}
