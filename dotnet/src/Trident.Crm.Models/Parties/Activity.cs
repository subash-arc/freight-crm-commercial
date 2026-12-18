// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Parties;

[CrmTable("CRM_ACTIVITY", "CRM_PARTY_PKG", "ACTIVITY")]
public partial class Activity : AuditedEntity
{
    [CrmKey] public long? ActivityId { get; set; }
    [Required, MaxLength(20), AllowedValues("LEAD", "OPPORTUNITY", "QUOTE", "PARTY")] public string LinkType { get; set; } = "";
    public long LinkId { get; set; }
    [Required, MaxLength(20), AllowedValues("CALL", "VISIT", "EMAIL", "MEETING", "NOTE")] public string ActivityType { get; set; } = "";
    public DateTime ActivityDate { get; set; }
    [MaxLength(200)] public string? Subject { get; set; }
    [MaxLength(4000)] public string? Notes { get; set; }
    public long? OwnerUserId { get; set; }
}
