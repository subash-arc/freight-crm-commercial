// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_VERSION", "CRM_QUOTE_PKG", "QUOTE_VERSION", Parent = "QUOTE_HEADER_ID")]
public partial class QuoteVersion : AuditedEntity
{
    [CrmKey] public long? QuoteVersionId { get; set; }
    public long QuoteHeaderId { get; set; }
    public int VersionNo { get; set; }
    public long? ParentVersionId { get; set; }
    [MaxLength(500)] public string? RevisionReason { get; set; }
    public long? IncotermId { get; set; }
    [MaxLength(100)] public string? IncotermPlace { get; set; }
    public long QuoteCurrencyId { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    [Required, MaxLength(20), AllowedValues("QUOTE_DATE", "CARGO_READY", "VESSEL_SAILING")] public string ValidityBasis { get; set; } = "QUOTE_DATE";
    public DateTime? CargoReadyDate { get; set; }
    public int? PaymentTermsDays { get; set; }
    [Range(1, 240)] public int? TermMonths { get; set; }
    [MaxLength(20), AllowedValues(null, "OPEN_BOOK", "FIXED_PRICE")] public string? PriceModel { get; set; }
    [MaxLength(1000)] public string? ManagementScope { get; set; }
    public long? ShipperId { get; set; }
    public long? ConsigneeId { get; set; }
    public long? NotifyPartyId { get; set; }
    public long? FxSnapshotId { get; set; }
    [MaxLength(2000)] public string? Remarks { get; set; }
    [ReadOnlyColumn] public decimal? TotalBuyBase { get; set; }
    [ReadOnlyColumn] public decimal? TotalSellBase { get; set; }
    [ReadOnlyColumn] public decimal? TotalPassThroughBase { get; set; }
    [ReadOnlyColumn] public decimal? MarginBase { get; set; }
    [ReadOnlyColumn] public decimal? MarginPct { get; set; }
    [ReadOnlyColumn] public decimal? TotalSellQuoteCcy { get; set; }
    [ReadOnlyColumn] public decimal? TotalTaxQuoteCcy { get; set; }
    [ReadOnlyColumn] public decimal? MonthlySellQuoteCcy { get; set; }
    [ReadOnlyColumn] public decimal? OneOffSellQuoteCcy { get; set; }
    [ReadOnlyColumn] public long? SelectedOptionId { get; set; }
    [ReadOnlyColumn, Required, MaxLength(20), AllowedValues("DRAFT", "PENDING_APPROVAL", "RELEASED", "SENT", "COUNTERED", "SUPERSEDED", "ACCEPTED", "DECLINED", "EXPIRED", "WITHDRAWN")] public string VersionStatus { get; set; } = "DRAFT";
    [ReadOnlyColumn, Required, MaxLength(20), AllowedValues("NOT_SUBMITTED", "PENDING", "APPROVED", "REJECTED", "RETURNED", "NOT_REQUIRED")] public string ApprovalStatus { get; set; } = "NOT_SUBMITTED";
    [ReadOnlyColumn] public bool IsFrozen { get; set; }
    [ReadOnlyColumn] public DateTime? SubmittedAt { get; set; }
    [ReadOnlyColumn] public DateTime? ReleasedAt { get; set; }
    [ReadOnlyColumn] public DateTime? SentAt { get; set; }
    [ReadOnlyColumn, MaxLength(500)] public string? SentTo { get; set; }
    [ReadOnlyColumn] public DateTime? CustomerResponseAt { get; set; }
}
