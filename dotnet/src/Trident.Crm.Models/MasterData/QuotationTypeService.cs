// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_QUOTATION_TYPE_SERVICE", "CRM_MASTER_PKG", "QUOTATION_TYPE_SERVICE", Parent = "QUOTATION_TYPE_ID", Deletable = true)]
public partial class QuotationTypeService : AuditedEntity
{
    [CrmKey] public long? QuotationTypeServiceId { get; set; }
    public long QuotationTypeId { get; set; }
    public long ServiceTypeId { get; set; }
    [MaxLength(100)] public string? DisplayName { get; set; }
    public int SortNo { get; set; }
}
