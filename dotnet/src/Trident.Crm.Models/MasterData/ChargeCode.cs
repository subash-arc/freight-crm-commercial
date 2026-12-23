// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_CHARGE_CODE", "CRM_MASTER_PKG", "CHARGE_CODE", HasActiveFilter = true)]
public partial class ChargeCode : AuditedEntity
{
    [CrmKey] public long? ChargeCodeId { get; set; }
    [Required, MaxLength(20), Column("CHARGE_CODE")] public string Code { get; set; } = "";
    [Required, MaxLength(150)] public string ChargeName { get; set; } = "";
    [MaxLength(30), AllowedValues("PER_SHIPMENT", "PER_CONTAINER", "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", "PER_TRUCK", "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON", "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM")] public string? DefaultBasis { get; set; }
    public bool IsSideRequired { get; set; }
    [Required, MaxLength(20), AllowedValues("FREIGHT", "ORIGIN", "DESTINATION", "CUSTOMS", "SURCHARGE", "PASS_THROUGH", "DOCUMENT", "OTHER")] public string ChargeCategory { get; set; } = "";
    [Required, MaxLength(20), AllowedValues("MARGIN", "AT_COST", "DISBURSEMENT")] public string DefaultBilling { get; set; } = "MARGIN";
    public long? DefaultTaxCodeId { get; set; }
    public bool IsPassThrough { get; set; }
    [MaxLength(30)] public string? GlRevenueAccount { get; set; }
    [MaxLength(30)] public string? GlCostAccount { get; set; }
    [MaxLength(200)] public string? ApplicableServices { get; set; }
    public bool IsActive { get; set; } = true;
}
