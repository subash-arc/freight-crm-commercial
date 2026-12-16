// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_TAX_CODE", "CRM_MASTER_PKG", "TAX_CODE", HasActiveFilter = true)]
public partial class TaxCode : AuditedEntity
{
    [CrmKey] public long? TaxCodeId { get; set; }
    [Required, MaxLength(20), Column("TAX_CODE")] public string Code { get; set; } = "";
    [Required, MaxLength(100)] public string TaxName { get; set; } = "";
    public long? CountryId { get; set; }
    public decimal RatePct { get; set; }
    [Required, MaxLength(20), AllowedValues("STANDARD", "ZERO", "EXEMPT", "OUT_OF_SCOPE")] public string TaxTreatment { get; set; } = "";
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}
