// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_FX_RATE", "CRM_MASTER_PKG", "FX_RATE")]
public partial class FxRate : AuditedEntity
{
    [CrmKey] public long? FxRateId { get; set; }
    public long FromCurrencyId { get; set; }
    public long ToCurrencyId { get; set; }
    public DateTime RateDate { get; set; }
    public decimal Rate { get; set; }
    [Required, MaxLength(20), AllowedValues("CBUAE", "SAMA", "BANK", "MANUAL")] public string RateSource { get; set; } = "";
    public decimal BufferPct { get; set; }
}
