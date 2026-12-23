// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_MARGIN_POLICY", "CRM_MASTER_PKG", "MARGIN_POLICY", HasActiveFilter = true)]
public partial class MarginPolicy : AuditedEntity
{
    [CrmKey] public long? MarginPolicyId { get; set; }
    public long LegalEntityId { get; set; }
    public long ServiceTypeId { get; set; }
    [Required, MaxLength(20), AllowedValues("ANY", "SPOT", "CONTRACT", "TENDER")] public string QuoteType { get; set; } = "ANY";
    public long? QuotationTypeId { get; set; }
    [MaxLength(20)] public string? CustomerSegment { get; set; }
    public decimal TargetMarginPct { get; set; }
    public decimal FloorMarginPct { get; set; }
    public decimal? MinMarginAmount { get; set; }
    public int DefaultValidityDays { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
}
