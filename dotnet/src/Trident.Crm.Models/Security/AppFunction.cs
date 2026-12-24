// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Security;

[CrmTable("CRM_APP_FUNCTION", "CRM_SECURITY_PKG", "APP_FUNCTION")]
public partial class AppFunction : AuditedEntity
{
    [CrmKey] public long? AppFunctionId { get; set; }
    [Required, MaxLength(30)] public string FunctionCode { get; set; } = "";
    [Required, MaxLength(100)] public string FunctionName { get; set; } = "";
    [Required, MaxLength(60)] public string FunctionGroup { get; set; } = "";
    [MaxLength(300)] public string? Description { get; set; }
    public bool HasView { get; set; }
    public bool HasCreate { get; set; }
    public bool HasEdit { get; set; }
    public bool HasApprove { get; set; }
    public int SortNo { get; set; }
}
