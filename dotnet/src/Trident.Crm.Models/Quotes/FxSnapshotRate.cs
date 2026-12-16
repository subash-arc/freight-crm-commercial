// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_FX_SNAPSHOT_RATE", "CRM_QUOTE_PKG", "FX_SNAPSHOT_RATE", Parent = "FX_SNAPSHOT_ID", Deletable = true)]
public partial class FxSnapshotRate : AuditedEntity
{
    [CrmKey] public long? FxSnapshotRateId { get; set; }
    public long FxSnapshotId { get; set; }
    public long CurrencyId { get; set; }
    public decimal RateToBase { get; set; }
    public decimal BufferPct { get; set; }
}
