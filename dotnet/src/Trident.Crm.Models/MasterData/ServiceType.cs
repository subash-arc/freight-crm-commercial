// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_SERVICE_TYPE", "CRM_MASTER_PKG", "SERVICE_TYPE", HasActiveFilter = true)]
public partial class ServiceType : AuditedEntity
{
    [CrmKey] public long? ServiceTypeId { get; set; }
    [Required, MaxLength(20)] public string ServiceCode { get; set; } = "";
    [Required, MaxLength(100)] public string ServiceName { get; set; } = "";
    [Required, MaxLength(20), AllowedValues("AIR", "OCEAN", "ROAD", "RAIL", "CUSTOMS", "COURIER", "WAREHOUSE", "INSURANCE", "GENERAL")] public string ModeGroup { get; set; } = "";
    public decimal? VolumetricDivisor { get; set; }
    public decimal? CbmToKgFactor { get; set; }
    [MaxLength(30), AllowedValues("PER_SHIPMENT", "PER_CONTAINER", "PER_KG", "PER_CHARGEABLE_KG", "PER_CBM", "PER_WM", "PER_BL", "PER_AWB", "PER_TRUCK", "PER_HS_LINE", "PER_BOE", "PER_PALLET", "PER_ORDER", "PER_PIECE", "PER_CARTON", "PER_SQM", "PER_HOUR", "PER_DROP", "PER_DAY", "PCT_OF_VALUE", "PCT_OF_FREIGHT", "LUMPSUM")] public string? DefaultBasis { get; set; }
    public int SortNo { get; set; }
    public bool IsActive { get; set; } = true;
}
