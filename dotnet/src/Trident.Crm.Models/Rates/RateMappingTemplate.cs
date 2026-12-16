// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Rates;

[CrmTable("CRM_RATE_MAPPING_TEMPLATE", "CRM_RATE_PKG", "RATE_MAPPING_TEMPLATE", HasActiveFilter = true)]
public partial class RateMappingTemplate : AuditedEntity
{
    [CrmKey] public long? RateMappingTemplateId { get; set; }
    [Required, MaxLength(100)] public string TemplateName { get; set; } = "";
    public long? VendorId { get; set; }
    [MaxLength(100)] public string? SheetName { get; set; }
    public int HeaderRowNo { get; set; }
    [Clob] public string? ColumnMapJson { get; set; }
    public long? DefaultCurrencyId { get; set; }
    public long? DefaultServiceTypeId { get; set; }
    public bool IsActive { get; set; } = true;
}
