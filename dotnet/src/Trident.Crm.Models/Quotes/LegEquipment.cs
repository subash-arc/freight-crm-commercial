// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_EQUIPMENT", "CRM_QUOTE_PKG", "LEG_EQUIPMENT", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegEquipment : AuditedEntity
{
    [CrmKey] public long? LegEquipmentId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public long EquipmentTypeId { get; set; }
    public int Quantity { get; set; }
    [Required, MaxLength(10), AllowedValues("COC", "SOC")] public string Ownership { get; set; } = "COC";
    public bool IsOverweight { get; set; }
    public bool IsOog { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }
}
