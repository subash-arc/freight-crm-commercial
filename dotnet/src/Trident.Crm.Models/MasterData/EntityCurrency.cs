// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_ENTITY_CURRENCY", "CRM_MASTER_PKG", "ENTITY_CURRENCY", Parent = "LEGAL_ENTITY_ID", Deletable = true)]
public partial class EntityCurrency : AuditedEntity
{
    [CrmKey] public long? EntityCurrencyId { get; set; }
    public long LegalEntityId { get; set; }
    public long CurrencyId { get; set; }
    public bool IsDefault { get; set; }
}
