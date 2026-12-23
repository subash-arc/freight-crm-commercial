// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Security;

[CrmTable("CRM_ROLE_PERMISSION", "CRM_SECURITY_PKG", "ROLE_PERMISSION", Parent = "ROLE_ID")]
public partial class RolePermission : AuditedEntity
{
    [CrmKey] public long? RolePermissionId { get; set; }
    public long RoleId { get; set; }
    public long AppFunctionId { get; set; }
    public bool CanView { get; set; }
    public bool CanCreate { get; set; }
    public bool CanEdit { get; set; }
    public bool CanApprove { get; set; }
}
