// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Parties;

[CrmTable("CRM_LEAD", "CRM_PARTY_PKG", "LEAD")]
public partial class Lead : AuditedEntity
{
    [CrmKey] public long? LeadId { get; set; }
    [MaxLength(50)] public string? LeadSource { get; set; }
    [Required, MaxLength(200)] public string CompanyName { get; set; } = "";
    [MaxLength(150)] public string? ContactName { get; set; }
    [MaxLength(200)] public string? Email { get; set; }
    [MaxLength(50)] public string? Phone { get; set; }
    public long? OwnerUserId { get; set; }
    [Required, MaxLength(20), AllowedValues("NEW", "QUALIFIED", "DISQUALIFIED", "CONVERTED")] public string LeadStatus { get; set; } = "NEW";
    public long? ConvertedPartyId { get; set; }
    [MaxLength(2000)] public string? Notes { get; set; }
}
