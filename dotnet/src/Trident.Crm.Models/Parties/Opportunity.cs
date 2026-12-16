// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Parties;

[CrmTable("CRM_OPPORTUNITY", "CRM_PARTY_PKG", "OPPORTUNITY")]
public partial class Opportunity : AuditedEntity
{
    [CrmKey] public long? OpportunityId { get; set; }
    [MaxLength(30)] public string? OpportunityNo { get; set; }
    public long PartyId { get; set; }
    public long? LeadId { get; set; }
    public long? OwnerUserId { get; set; }
    [Required, MaxLength(20), AllowedValues("PROSPECTING", "QUALIFICATION", "QUOTING", "NEGOTIATION", "WON", "LOST")] public string Stage { get; set; } = "QUOTING";
    [MaxLength(500)] public string? TradeLanes { get; set; }
    [MaxLength(100)] public string? EstMonthlyVolume { get; set; }
    public decimal? EstRevenue { get; set; }
    public long? EstRevenueCurrencyId { get; set; }
    public DateTime? ExpectedCloseDate { get; set; }
    [MaxLength(2000)] public string? Notes { get; set; }
}
