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
    public int SortNo { get; set; }
    public bool IsActive { get; set; } = true;
}
