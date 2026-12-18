// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_ROLE", "CRM_MASTER_PKG", "ROLE", HasActiveFilter = true)]
public partial class Role : AuditedEntity
{
    [CrmKey] public long? RoleId { get; set; }
    [Required, MaxLength(20)] public string RoleCode { get; set; } = "";
    [Required, MaxLength(60)] public string RoleName { get; set; } = "";
    public int RankNo { get; set; }
    public bool CanApprove { get; set; }
    public bool CanSeeBuyRates { get; set; } = true;
    public bool IsActive { get; set; } = true;
}
