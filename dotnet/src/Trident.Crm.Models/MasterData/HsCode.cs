// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_HS_CODE", "CRM_MASTER_PKG", "HS_CODE", HasActiveFilter = true)]
public partial class HsCode : AuditedEntity
{
    [CrmKey] public long? HsCodeId { get; set; }
    [Required, MaxLength(12), Column("HS_CODE")] public string Code { get; set; } = "";
    [Required, MaxLength(500)] public string Description { get; set; } = "";
    public long? CountryId { get; set; }
    public decimal? DutyRatePct { get; set; }
    public bool IsRestricted { get; set; }
    public bool IsProhibited { get; set; }
    [MaxLength(100)] public string? PermitAuthority { get; set; }
    public bool IsActive { get; set; } = true;
}
