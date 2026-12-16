// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_TAX_RULE", "CRM_MASTER_PKG", "TAX_RULE", HasActiveFilter = true)]
public partial class TaxRule : AuditedEntity
{
    [CrmKey] public long? TaxRuleId { get; set; }
    public long CountryId { get; set; }
    [MaxLength(20), AllowedValues("FREIGHT", "ORIGIN", "DESTINATION", "CUSTOMS", "SURCHARGE", "PASS_THROUGH", "DOCUMENT", "OTHER")] public string? ChargeCategory { get; set; }
    public long? ServiceTypeId { get; set; }
    [Required, MaxLength(20), AllowedValues("ANY", "INTERNATIONAL", "ORIGIN", "DESTINATION", "LOCAL")] public string PlaceOfSupply { get; set; } = "ANY";
    [Required, MaxLength(20), AllowedValues("ANY", "REGISTERED", "UNREGISTERED")] public string CustomerVatStatus { get; set; } = "ANY";
    public long TaxCodeId { get; set; }
    public int PriorityNo { get; set; }
    public bool IsActive { get; set; } = true;
}
