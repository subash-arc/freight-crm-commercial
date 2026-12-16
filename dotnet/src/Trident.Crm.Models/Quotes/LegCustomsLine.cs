// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_CUSTOMS_LINE", "CRM_QUOTE_PKG", "LEG_CUSTOMS_LINE", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegCustomsLine : AuditedEntity
{
    [CrmKey] public long? LegCustomsLineId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public int LineNo { get; set; }
    public long? HsCodeId { get; set; }
    [MaxLength(12)] public string? HsCodeText { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public long? OriginCountryId { get; set; }
    public decimal? CustomsValue { get; set; }
    public long? ValueCurrencyId { get; set; }
    public decimal? DutyRatePct { get; set; }
    public decimal? EstDuty { get; set; }
    public decimal? EstVat { get; set; }
    [MaxLength(30)] public string? ExemptionCode { get; set; }
}
