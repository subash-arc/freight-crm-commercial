// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_LEGAL_ENTITY", "CRM_MASTER_PKG", "LEGAL_ENTITY", HasActiveFilter = true)]
public partial class LegalEntity : AuditedEntity
{
    [CrmKey] public long? LegalEntityId { get; set; }
    [Required, MaxLength(10)] public string EntityCode { get; set; } = "";
    [Required, MaxLength(200)] public string EntityName { get; set; } = "";
    public long CountryId { get; set; }
    public long BaseCurrencyId { get; set; }
    /// <summary>Region name, e.g. Asia/Riyadh: everything recorded in this entity carries this local time.</summary>
    [Required, MaxLength(50)] public string TimeZone { get; set; } = "";
    [MaxLength(30)] public string? VatRegNo { get; set; }
    [MaxLength(50)] public string? TradeLicenceNo { get; set; }
    [MaxLength(50)] public string? CustomsBrokerLicenceNo { get; set; }
    [MaxLength(20)] public string? IataAgentCode { get; set; }
    [MaxLength(30)] public string? FiataMemberNo { get; set; }
    [MaxLength(30)] public string? EinvoiceProfile { get; set; }
    [MaxLength(500)] public string? AddressText { get; set; }
    public bool IsActive { get; set; } = true;
}
