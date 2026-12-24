// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_APPROVAL", "CRM_QUOTE_PKG", "QUOTE_APPROVAL", Parent = "QUOTE_VERSION_ID")]
public partial class QuoteApproval : AuditedEntity
{
    [CrmKey] public long? QuoteApprovalId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? ApprovalRuleId { get; set; }
    public int StepNo { get; set; }
    public long? RequiredRoleId { get; set; }
    public long? AssignedToId { get; set; }
    [MaxLength(500)] public string? TriggerReason { get; set; }
    [Required, MaxLength(20), AllowedValues("PENDING", "APPROVED", "REJECTED", "RETURNED", "FORWARDED", "CANCELLED")] public string Decision { get; set; } = "PENDING";
    public long? DecidedById { get; set; }
    public DateTime? DecidedAt { get; set; }
    [MaxLength(1000)] public string? DecisionComment { get; set; }
    /// <summary>Empty = the step is about the whole quotation.</summary>
    public long? DepartmentId { get; set; }
    /// <summary>The services the step covers, as they were when it was submitted.</summary>
    [MaxLength(500)] public string? ScopeText { get; set; }
    public decimal? ScopeSellBase { get; set; }
    public decimal? ScopeMarginBase { get; set; }
    /// <summary>The approver who delegated the step, when somebody else decides it.</summary>
    public long? OnBehalfOfId { get; set; }
}
