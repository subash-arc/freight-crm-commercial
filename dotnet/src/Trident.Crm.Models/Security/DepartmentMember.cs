// Follows the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Security;

/// <summary>A person who approves for a department in one legal entity, and the role they do it in.</summary>
[CrmTable("CRM_DEPARTMENT_MEMBER", "CRM_APPROVAL_PKG", "DEPARTMENT_MEMBER", Parent = "DEPARTMENT_ID", Deletable = true)]
public partial class DepartmentMember : AuditedEntity
{
    [CrmKey] public long? DepartmentMemberId { get; set; }
    public long DepartmentId { get; set; }
    public long LegalEntityId { get; set; }
    public long AppUserId { get; set; }
    public long RoleId { get; set; }
}
