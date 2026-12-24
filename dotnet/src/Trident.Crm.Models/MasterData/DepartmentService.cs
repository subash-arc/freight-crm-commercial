// Follows the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

/// <summary>The department that answers for a service; a row for a quotation type or a legal entity beats a general one.</summary>
[CrmTable("CRM_DEPARTMENT_SERVICE", "CRM_APPROVAL_PKG", "DEPARTMENT_SERVICE", Parent = "DEPARTMENT_ID", Deletable = true)]
public partial class DepartmentService : AuditedEntity
{
    [CrmKey] public long? DepartmentServiceId { get; set; }
    public long DepartmentId { get; set; }
    public long ServiceTypeId { get; set; }
    public long? QuotationTypeId { get; set; }
    public long? LegalEntityId { get; set; }
}
