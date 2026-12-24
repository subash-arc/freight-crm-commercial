// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_APPROVAL_RULE", "CRM_MASTER_PKG", "APPROVAL_RULE", HasActiveFilter = true)]
public partial class ApprovalRule : AuditedEntity
{
    [CrmKey] public long? ApprovalRuleId { get; set; }
    [Required, MaxLength(30)] public string RuleCode { get; set; } = "";
    [Required, MaxLength(150)] public string RuleName { get; set; } = "";
    [Required, MaxLength(30), AllowedValues("ALWAYS", "MARGIN_BELOW_TARGET", "MARGIN_BELOW_FLOOR", "MIN_MARGIN_AMOUNT", "CREDIT_LIMIT_BREACH", "MANUAL_BUY_RATE", "VALIDITY_EXCEEDED", "PAYMENT_TERMS_EXCEEDED")] public string ConditionType { get; set; } = "";
    public decimal? ThresholdValue { get; set; }
    [Required, MaxLength(20), AllowedValues("LINE_MANAGER", "ROLE", "DEPARTMENT")] public string ApproverType { get; set; } = "";
    public long? RequiredRoleId { get; set; }
    public int StepNo { get; set; }
    public long? LegalEntityId { get; set; }
    public bool IsActive { get; set; } = true;
}
