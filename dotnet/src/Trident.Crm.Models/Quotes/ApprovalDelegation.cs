// Follows the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

/// <summary>Approvals one person hands to another for a period. Without a department it covers steps for the whole quotation.</summary>
[CrmTable("CRM_APPROVAL_DELEGATION", "CRM_APPROVAL_PKG", "APPROVAL_DELEGATION", HasActiveFilter = true)]
public partial class ApprovalDelegation : AuditedEntity
{
    [CrmKey] public long? ApprovalDelegationId { get; set; }
    public long LegalEntityId { get; set; }
    public long FromUserId { get; set; }
    public long ToUserId { get; set; }
    public long RoleId { get; set; }
    public long? DepartmentId { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    [MaxLength(500)] public string? Reason { get; set; }
    public bool IsActive { get; set; } = true;
}
