// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Parties;

[CrmTable("CRM_PARTY", "CRM_PARTY_PKG", "PARTY")]
public partial class Party : AuditedEntity
{
    [CrmKey] public long? PartyId { get; set; }
    [Required, MaxLength(20)] public string PartyCode { get; set; } = "";
    [Required, MaxLength(200)] public string PartyName { get; set; } = "";
    [Required, MaxLength(20), AllowedValues("COMPANY", "INDIVIDUAL")] public string PartyType { get; set; } = "COMPANY";
    public bool IsCustomer { get; set; }
    public bool IsVendor { get; set; }
    public bool IsAgent { get; set; }
    public bool IsCarrier { get; set; }
    [MaxLength(20), AllowedValues("DIRECT", "AGENT", "FORWARDER", "KEY_ACCOUNT")] public string? CustomerSegment { get; set; }
    public long? CountryId { get; set; }
    [MaxLength(50)] public string? TradeLicenceNo { get; set; }
    [MaxLength(30)] public string? VatRegNo { get; set; }
    [MaxLength(30)] public string? ImporterCode { get; set; }
    public DateTime? ImporterCodeExpiry { get; set; }
    [MaxLength(50)] public string? BrokerAuthRef { get; set; }
    public DateTime? BrokerAuthExpiry { get; set; }
    [MaxLength(4)] public string? ScacCode { get; set; }
    [MaxLength(3)] public string? IataPrefix { get; set; }
    public int? CreditTermsDays { get; set; }
    public decimal? CreditLimit { get; set; }
    public long? CreditCurrencyId { get; set; }
    public decimal? OutstandingAmount { get; set; }
    public long? DefaultCurrencyId { get; set; }
    [Required, MaxLength(20), AllowedValues("PROSPECT", "ACTIVE", "BLOCKED", "INACTIVE")] public string PartyStatus { get; set; } = "ACTIVE";
    [MaxLength(500)] public string? AddressText { get; set; }
    public long? OwnerUserId { get; set; }
}
