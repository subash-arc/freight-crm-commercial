// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_COUNTRY", "CRM_MASTER_PKG", "COUNTRY", HasActiveFilter = true)]
public partial class Country : AuditedEntity
{
    [CrmKey] public long? CountryId { get; set; }
    [Required, MaxLength(2)] public string CountryCode { get; set; } = "";
    [Required, MaxLength(100)] public string CountryName { get; set; } = "";
    public bool IsGcc { get; set; }
    public bool IsActive { get; set; } = true;
}
