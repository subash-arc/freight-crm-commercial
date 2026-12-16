// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_LOCATION", "CRM_MASTER_PKG", "LOCATION", HasActiveFilter = true)]
public partial class Location : AuditedEntity
{
    [CrmKey] public long? LocationId { get; set; }
    [Required, MaxLength(10)] public string LocationCode { get; set; } = "";
    [Required, MaxLength(150)] public string LocationName { get; set; } = "";
    public long CountryId { get; set; }
    [Required, MaxLength(20), AllowedValues("SEAPORT", "AIRPORT", "ICD", "RAIL_TERMINAL", "BORDER_POST", "CITY", "WAREHOUSE", "FREE_ZONE")] public string LocationType { get; set; } = "";
    [MaxLength(3)] public string? IataCode { get; set; }
    public bool IsActive { get; set; } = true;
}
