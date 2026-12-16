// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Security;

[CrmTable("CRM_USER_ROLE", "CRM_SECURITY_PKG", "USER_ROLE", Parent = "APP_USER_ID", Deletable = true)]
public partial class UserRole : AuditedEntity
{
    [CrmKey] public long? UserRoleId { get; set; }
    public long AppUserId { get; set; }
    public long RoleId { get; set; }
    public long LegalEntityId { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public long? DelegatedFromId { get; set; }
}
