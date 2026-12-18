// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_QUOTE_ACCEPTANCE", "CRM_QUOTE_PKG", "QUOTE_ACCEPTANCE", Parent = "QUOTE_VERSION_ID")]
public partial class QuoteAcceptance : AuditedEntity
{
    [CrmKey] public long? QuoteAcceptanceId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? QuoteOptionId { get; set; }
    [MaxLength(150)] public string? AcceptedByName { get; set; }
    [Required, MaxLength(20), AllowedValues("SIGNATURE", "EMAIL", "PORTAL", "PHONE")] public string AcceptanceChannel { get; set; } = "";
    [MaxLength(100)] public string? CustomerPoRef { get; set; }
    public DateTime AcceptedAt { get; set; }
    [MaxLength(1000)] public string? Remarks { get; set; }
}
