// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Parties;

[CrmTable("CRM_CONTACT", "CRM_PARTY_PKG", "CONTACT", Parent = "PARTY_ID", Deletable = true)]
public partial class Contact : AuditedEntity
{
    [CrmKey] public long? ContactId { get; set; }
    public long PartyId { get; set; }
    [Required, MaxLength(150)] public string ContactName { get; set; } = "";
    [MaxLength(200)] public string? Email { get; set; }
    [MaxLength(50)] public string? Phone { get; set; }
    [MaxLength(100)] public string? JobTitle { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; } = true;
}
