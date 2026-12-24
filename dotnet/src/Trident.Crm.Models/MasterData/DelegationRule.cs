// Follows the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

/// <summary>Which role may delegate its approvals to which role.</summary>
[CrmTable("CRM_DELEGATION_RULE", "CRM_APPROVAL_PKG", "DELEGATION_RULE", HasActiveFilter = true)]
public partial class DelegationRule : AuditedEntity
{
    [CrmKey] public long? DelegationRuleId { get; set; }
    [Required, MaxLength(150)] public string RuleName { get; set; } = "";
    public long FromRoleId { get; set; }
    public long ToRoleId { get; set; }
    public bool SameDepartment { get; set; } = true;
    public bool IsActive { get; set; } = true;
}
