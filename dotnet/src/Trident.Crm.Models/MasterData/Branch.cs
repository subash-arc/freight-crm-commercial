// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_BRANCH", "CRM_MASTER_PKG", "BRANCH", HasActiveFilter = true)]
public partial class Branch : AuditedEntity
{
    [CrmKey] public long? BranchId { get; set; }
    public long LegalEntityId { get; set; }
    [Required, MaxLength(10)] public string BranchCode { get; set; } = "";
    [Required, MaxLength(100)] public string BranchName { get; set; } = "";
    [MaxLength(60)] public string? City { get; set; }
    public bool IsActive { get; set; } = true;
}
