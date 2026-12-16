// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Rates;

[CrmTable("CRM_CONTRACT", "CRM_RATE_PKG", "CONTRACT")]
public partial class Contract : AuditedEntity
{
    [CrmKey] public long? ContractId { get; set; }
    [Required, MaxLength(30)] public string ContractNo { get; set; } = "";
    [Required, MaxLength(10), AllowedValues("BUY", "SELL")] public string ContractSide { get; set; } = "";
    public long PartyId { get; set; }
    public long LegalEntityId { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public long? RenewalOfId { get; set; }
    public bool AutoRenew { get; set; }
    public int NoticeDays { get; set; }
    public long? CurrencyId { get; set; }
    public int? PaymentTermsDays { get; set; }
    [MaxLength(200)] public string? VolumeCommitment { get; set; }
    [Required, MaxLength(20), AllowedValues("FIXED", "FLOATING")] public string SurchargePolicy { get; set; } = "FIXED";
    [Required, MaxLength(20), AllowedValues("DRAFT", "PENDING_APPROVAL", "ACTIVE", "EXPIRING", "EXPIRED", "SUPERSEDED", "CANCELLED")] public string ContractStatus { get; set; } = "DRAFT";
    public long? OriginQuoteVersionId { get; set; }
    [MaxLength(1000)] public string? Remarks { get; set; }
}
