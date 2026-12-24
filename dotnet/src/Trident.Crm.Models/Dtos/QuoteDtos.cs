using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Models.Dtos;

/// <summary>Row returned by CRM_QUOTE_PKG.SEARCH_QUOTES.</summary>
public sealed class QuoteSearchRow
{
    public long QuoteHeaderId { get; set; }
    public string QuoteNo { get; set; } = "";
    public long LegalEntityId { get; set; }
    public long CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string QuoteType { get; set; } = "";
    public long QuotationTypeId { get; set; }
    public string QuotationTypeName { get; set; } = "";
    public string Direction { get; set; } = "";
    public string? ServiceScope { get; set; }
    public string? CustomerRef { get; set; }
    public string HeaderStatus { get; set; } = "";
    public long OwnerUserId { get; set; }
    public string? OwnerName { get; set; }
    public DateTime CreatedAt { get; set; }
    public long? CurrentVersionId { get; set; }
    public long? ApprovedVersionId { get; set; }
    public int? VersionNo { get; set; }
    public string? VersionStatus { get; set; }
    public string? ApprovalStatus { get; set; }
    public DateTime? ValidTo { get; set; }
    public string? QuoteCurrencyCode { get; set; }
    public decimal? TotalSellQuoteCcy { get; set; }
    public decimal? MarginPct { get; set; }
}

public sealed record QuoteSearchFilter
{
    public long? LegalEntityId { get; set; }
    public long? CustomerId { get; set; }
    public string? HeaderStatus { get; set; }
    public long? OwnerUserId { get; set; }
    public string? Text { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public long? QuotationTypeId { get; set; }
}

/// <summary>A whole quote version with every child collection (CRM_QUOTE_PKG.GET_VERSION_BUNDLE).</summary>
public sealed class QuoteVersionBundle
{
    public QuoteVersion Version { get; set; } = new();
    public List<QuoteOption> Options { get; set; } = [];
    public List<QuoteCargoLine> Cargo { get; set; } = [];
    public List<QuoteLeg> Legs { get; set; } = [];
    public List<LegAir> Air { get; set; } = [];
    public List<LegOcean> Ocean { get; set; } = [];
    public List<LegRoad> Road { get; set; } = [];
    public List<LegRail> Rail { get; set; } = [];
    public List<LegCustoms> Customs { get; set; } = [];
    public List<LegCustomsLine> CustomsLines { get; set; } = [];
    public List<LegCourier> Courier { get; set; } = [];
    public List<LegWarehouse> Warehouse { get; set; } = [];
    public List<LegEquipment> Equipment { get; set; } = [];
    public List<QuoteCharge> Charges { get; set; } = [];
    public List<QuoteTerm> Terms { get; set; } = [];
    public List<QuoteApproval> Approvals { get; set; } = [];
}

/// <summary>What the signed-in user may do with this quote.</summary>
public sealed record QuoteRights(bool Edit, bool Send, bool Answer, bool Close, bool Reopen, bool Handover, bool SeeCost, bool EditCost);

public sealed class QuoteDetail
{
    public QuoteRights? Rights { get; set; }
    public QuoteHeader Header { get; set; } = new();
    public List<QuoteVersion> Versions { get; set; } = [];
    /// <summary>Last day on which a lost or cancelled quote can be reopened; empty for any other status.</summary>
    public DateTime? ReopenUntil { get; set; }
    public List<QuoteStatusHistory> History { get; set; } = [];
    /// <summary>Set when a quote is created: template lines that could not be copied, and why.</summary>
    public List<string> Warnings { get; set; } = [];
}

public sealed class PendingApprovalRow
{
    public long QuoteApprovalId { get; set; }
    public long QuoteVersionId { get; set; }
    public int StepNo { get; set; }
    public long? RequiredRoleId { get; set; }
    public string? RequiredRoleName { get; set; }
    public long? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public string? ScopeText { get; set; }
    public decimal? ScopeSellBase { get; set; }
    public decimal? ScopeMarginBase { get; set; }
    public long? AssignedToId { get; set; }
    public long? OnBehalfOfId { get; set; }
    public long LegalEntityId { get; set; }
    public long OwnerUserId { get; set; }
    public long? VersionCreatedById { get; set; }
    /// <summary>The signed-in user may hand this step to somebody else.</summary>
    public bool CanDelegate { get; set; }
    /// <summary>Name of the role the step can be forwarded to; empty = it cannot.</summary>
    public string? ForwardTo { get; set; }
    public string? TriggerReason { get; set; }
    public int RowVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public long QuoteHeaderId { get; set; }
    public string QuoteNo { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public int VersionNo { get; set; }
    public decimal? MarginPct { get; set; }
    public decimal? TotalSellBase { get; set; }
    public decimal? MarginBase { get; set; }
    public string? RequestedByName { get; set; }
}

public sealed class VersionToExpireRow
{
    public long QuoteVersionId { get; set; }
    public long QuoteHeaderId { get; set; }
    public int VersionNo { get; set; }
    public string VersionStatus { get; set; } = "";
    public DateTime ValidTo { get; set; }
}

// ---- commands from the UI ----

public sealed class CreateQuoteRequest
{
    public long LegalEntityId { get; set; }
    public long? BranchId { get; set; }
    public long? OpportunityId { get; set; }
    public long CustomerId { get; set; }
    public long? ContactId { get; set; }
    public long? SalespersonId { get; set; }
    /// <summary>What kind of work is quoted (Freight and customs, Local transport...); empty = the template's type, else freight.</summary>
    public long? QuotationTypeId { get; set; }
    public string QuoteType { get; set; } = "SPOT";
    public string Direction { get; set; } = "IMPORT";
    public string? CustomerRef { get; set; }
    public string? EnquiryChannel { get; set; }
    public DateTime? EnquiryReceivedAt { get; set; }
    public long QuoteCurrencyId { get; set; }
    public long? IncotermId { get; set; }
    public string? IncotermPlace { get; set; }
    public DateTime? CargoReadyDate { get; set; }
    /// <summary>Contract term; empty = the template's term, else a single job. Not used on freight.</summary>
    [Range(1, 240)] public int? TermMonths { get; set; }
    /// <summary>Start from this template: its services, containers, charges, prices and terms are copied.</summary>
    public long? QuoteTemplateId { get; set; }
    /// <summary>
    /// Service codes to pre-create as legs on option A, e.g. ["OCEAN_FCL","CUSTOMS","ROAD_FTL"]. With a template: the
    /// template's services to keep plus any extra ones; empty keeps them all.
    /// </summary>
    public List<string> Services { get; set; } = [];
}

public sealed record SubmitResult(string VersionStatus, string ApprovalStatus, IReadOnlyList<string> Reasons);
public sealed record ReviseRequest(string Reason);
public sealed record SendRequest(string SentTo, string? Remarks);
public sealed record ApprovalDecisionRequest(string Decision, string? Comment, int RowVersion);

public sealed class CustomerResponseRequest
{
    /// <summary>ACCEPTED, DECLINED or COUNTERED.</summary>
    public string Response { get; set; } = "";
    public long? QuoteOptionId { get; set; }
    public string? AcceptedByName { get; set; }
    public string AcceptanceChannel { get; set; } = "EMAIL";
    public string? CustomerPoRef { get; set; }
    public string? LostReason { get; set; }
    public string? CompetitorName { get; set; }
    public string? Remarks { get; set; }
}

public sealed record MarkLostRequest(string LostReason, string? Remarks, string? CompetitorName);
public sealed record CancelRequest(string Reason, string? Remarks);
/// <summary>Why a quote is reopened, or an offer withdrawn.</summary>
public sealed record ReasonRequest(string Reason);
public sealed record HandoverRequest(string? JobRef, string? Remarks);
