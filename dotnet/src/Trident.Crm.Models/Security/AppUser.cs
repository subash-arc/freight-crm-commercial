// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Security;

[CrmTable("CRM_APP_USER", "CRM_SECURITY_PKG", "APP_USER", HasActiveFilter = true)]
public partial class AppUser : AuditedEntity
{
    [CrmKey] public long? AppUserId { get; set; }
    [Required, MaxLength(100)] public string LoginName { get; set; } = "";
    [Required, MaxLength(150)] public string FullName { get; set; } = "";
    [MaxLength(200)] public string? Email { get; set; }
    public long LegalEntityId { get; set; }
    public long? BranchId { get; set; }
    public long? LineManagerId { get; set; }
    public bool IsActive { get; set; } = true;
}
