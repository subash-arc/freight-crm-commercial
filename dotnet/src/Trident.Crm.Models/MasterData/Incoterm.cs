// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_INCOTERM", "CRM_MASTER_PKG", "INCOTERM", HasActiveFilter = true)]
public partial class Incoterm : AuditedEntity
{
    [CrmKey] public long? IncotermId { get; set; }
    [Required, MaxLength(3)] public string IncotermCode { get; set; } = "";
    [Required, MaxLength(60)] public string IncotermName { get; set; } = "";
    public bool SellerPaysExportClearance { get; set; }
    public bool SellerPaysMainCarriage { get; set; }
    public bool SellerPaysDestination { get; set; }
    public bool SellerPaysImportClearance { get; set; }
    public bool SellerPaysDuties { get; set; }
    [MaxLength(100)] public string? RiskTransferPoint { get; set; }
    public bool IsActive { get; set; } = true;
}
