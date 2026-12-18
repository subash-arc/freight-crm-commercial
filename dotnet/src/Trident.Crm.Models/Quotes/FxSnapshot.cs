// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_FX_SNAPSHOT", "CRM_QUOTE_PKG", "FX_SNAPSHOT")]
public partial class FxSnapshot : AuditedEntity
{
    [CrmKey] public long? FxSnapshotId { get; set; }
    public long BaseCurrencyId { get; set; }
    [Required, MaxLength(20)] public string RateSource { get; set; } = "";
    public DateTime TakenAt { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }
}
