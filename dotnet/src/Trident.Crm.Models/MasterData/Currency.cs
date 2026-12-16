// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_CURRENCY", "CRM_MASTER_PKG", "CURRENCY", HasActiveFilter = true)]
public partial class Currency : AuditedEntity
{
    [CrmKey] public long? CurrencyId { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "";
    [Required, MaxLength(60)] public string CurrencyName { get; set; } = "";
    public int DecimalPlaces { get; set; }
    public bool IsActive { get; set; } = true;
}
