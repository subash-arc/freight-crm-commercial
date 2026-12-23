// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Templates;

[CrmTable("CRM_TEMPLATE_EQUIPMENT", "CRM_TEMPLATE_PKG", "TEMPLATE_EQUIPMENT", Parent = "TEMPLATE_LEG_ID")]
public partial class TemplateEquipment : AuditedEntity
{
    [CrmKey] public long? TemplateEquipmentId { get; set; }
    public long TemplateLegId { get; set; }
    public long QuoteTemplateId { get; set; }
    public long EquipmentTypeId { get; set; }
    public int Quantity { get; set; } = 1;
    [Required, MaxLength(10), AllowedValues("COC", "SOC")] public string Ownership { get; set; } = "COC";
}
