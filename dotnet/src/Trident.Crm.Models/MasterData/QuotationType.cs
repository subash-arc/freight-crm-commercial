// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_QUOTATION_TYPE", "CRM_MASTER_PKG", "QUOTATION_TYPE", HasActiveFilter = true)]
public partial class QuotationType : AuditedEntity
{
    [CrmKey] public long? QuotationTypeId { get; set; }
    [Required, MaxLength(20)] public string TypeCode { get; set; } = "";
    [Required, MaxLength(100)] public string TypeName { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsFreight { get; set; }
    public int SortNo { get; set; }
    public bool IsActive { get; set; } = true;
}
