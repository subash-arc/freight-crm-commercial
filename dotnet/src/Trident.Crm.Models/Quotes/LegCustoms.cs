// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_CUSTOMS", "CRM_QUOTE_PKG", "LEG_CUSTOMS", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegCustoms : AuditedEntity
{
    [CrmKey] public long? LegCustomsId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    [Required, MaxLength(30), AllowedValues("IMPORT", "EXPORT", "TRANSIT", "RE_EXPORT", "TEMPORARY_ADMISSION", "FREE_ZONE")] public string DeclarationType { get; set; } = "";
    [MaxLength(100)] public string? CustomsAuthority { get; set; }
    public long? CustomsLocationId { get; set; }
    [MaxLength(20), AllowedValues("SEA", "AIR", "LAND", "COURIER")] public string? ClearingMode { get; set; }
    public int? HsLineCount { get; set; }
    public bool InspectionExpected { get; set; }
    public bool BondRequired { get; set; }
    [MaxLength(500)] public string? PermitsRequired { get; set; }
    [Required, MaxLength(30), AllowedValues("CUSTOMER_CODE", "OWN_CODE", "COURIER_CONSOLIDATED")] public string ImporterOfRecord { get; set; } = "CUSTOMER_CODE";
    [MaxLength(30)] public string? CustomerImporterCode { get; set; }
    [MaxLength(50)] public string? BrokerAuthRef { get; set; }
    [MaxLength(30), AllowedValues("CONSIGNEE", "SHIPPER", "FORWARDER_ACCOUNT")] public string? DutyPayer { get; set; }
    [MaxLength(30), AllowedValues("CUSTOMER_ACCOUNT", "OUR_DEPOSIT", "OUR_CREDIT")] public string? DutyPaymentMethod { get; set; }
    [MaxLength(30), AllowedValues("CIF", "FOB_PLUS_FREIGHT", "TRANSACTION")] public string? CustomsValueBasis { get; set; }
}
