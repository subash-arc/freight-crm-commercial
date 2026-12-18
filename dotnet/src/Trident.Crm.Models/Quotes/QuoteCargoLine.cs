// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_CARGO_LINE", "CRM_QUOTE_PKG", "QUOTE_CARGO_LINE", Parent = "QUOTE_VERSION_ID", Deletable = true)]
public partial class QuoteCargoLine : AuditedEntity
{
    [CrmKey] public long? QuoteCargoLineId { get; set; }
    public long QuoteVersionId { get; set; }
    public int LineNo { get; set; }
    [Required, MaxLength(200)] public string Commodity { get; set; } = "";
    public long? HsCodeId { get; set; }
    public int? PackageCount { get; set; }
    public long? PackageTypeId { get; set; }
    public decimal? LengthCm { get; set; }
    public decimal? WidthCm { get; set; }
    public decimal? HeightCm { get; set; }
    public decimal? GrossWeightKg { get; set; }
    public decimal? VolumeCbm { get; set; }
    public bool IsStackable { get; set; } = true;
    public bool IsDg { get; set; }
    [MaxLength(10)] public string? DgClass { get; set; }
    [MaxLength(10)] public string? UnNo { get; set; }
    public decimal? TempMinC { get; set; }
    public decimal? TempMaxC { get; set; }
    public decimal? CargoValue { get; set; }
    public long? CargoValueCurrencyId { get; set; }
}
