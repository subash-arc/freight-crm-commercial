// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_EQUIPMENT_TYPE", "CRM_MASTER_PKG", "EQUIPMENT_TYPE", HasActiveFilter = true)]
public partial class EquipmentType : AuditedEntity
{
    [CrmKey] public long? EquipmentTypeId { get; set; }
    [Required, MaxLength(10)] public string EquipmentCode { get; set; } = "";
    [Required, MaxLength(100)] public string EquipmentName { get; set; } = "";
    [MaxLength(4)] public string? IsoCode { get; set; }
    [Required, MaxLength(20), AllowedValues("CONTAINER", "TRUCK", "WAGON", "ULD")] public string EquipmentClass { get; set; } = "";
    public decimal? TeuFactor { get; set; }
    public decimal? MaxPayloadKg { get; set; }
    public bool IsReefer { get; set; }
    public bool IsActive { get; set; } = true;
}
