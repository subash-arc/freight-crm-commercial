// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_PACKAGE_TYPE", "CRM_MASTER_PKG", "PACKAGE_TYPE", HasActiveFilter = true)]
public partial class PackageType : AuditedEntity
{
    [CrmKey] public long? PackageTypeId { get; set; }
    [Required, MaxLength(5)] public string PackageCode { get; set; } = "";
    [Required, MaxLength(60)] public string PackageName { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
