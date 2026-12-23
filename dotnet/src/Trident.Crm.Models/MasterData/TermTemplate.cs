// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_TERM_TEMPLATE", "CRM_MASTER_PKG", "TERM_TEMPLATE", HasActiveFilter = true)]
public partial class TermTemplate : AuditedEntity
{
    [CrmKey] public long? TermTemplateId { get; set; }
    [Required, MaxLength(30)] public string TermCode { get; set; } = "";
    [Required, MaxLength(20), AllowedValues("INCLUSION", "EXCLUSION", "CONDITION", "VALIDITY", "FX", "LIABILITY", "PAYMENT")] public string TermCategory { get; set; } = "";
    public long? ServiceTypeId { get; set; }
    public long? QuotationTypeId { get; set; }
    public long? LegalEntityId { get; set; }
    [Required, MaxLength(4000)] public string TermText { get; set; } = "";
    public int SortNo { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}
