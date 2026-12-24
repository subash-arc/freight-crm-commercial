// Follows the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

/// <summary>A department that reviews and approves its own services on a quotation.</summary>
[CrmTable("CRM_DEPARTMENT", "CRM_APPROVAL_PKG", "DEPARTMENT", HasActiveFilter = true)]
public partial class Department : AuditedEntity
{
    [CrmKey] public long? DepartmentId { get; set; }
    [Required, MaxLength(20)] public string DepartmentCode { get; set; } = "";
    [Required, MaxLength(100)] public string DepartmentName { get; set; } = "";
    public int SortNo { get; set; }
    public bool IsActive { get; set; } = true;
}
