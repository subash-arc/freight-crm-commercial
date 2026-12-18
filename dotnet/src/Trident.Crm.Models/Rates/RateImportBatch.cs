// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Rates;

[CrmTable("CRM_RATE_IMPORT_BATCH", "CRM_RATE_PKG", "RATE_IMPORT_BATCH")]
public partial class RateImportBatch : AuditedEntity
{
    [CrmKey] public long? RateImportBatchId { get; set; }
    [Required, MaxLength(30)] public string BatchNo { get; set; } = "";
    [Required, MaxLength(20), AllowedValues("EXCEL_UPLOAD", "EMAIL", "CARRIER_PORTAL", "API", "MANUAL")] public string SourceType { get; set; } = "";
    public long? VendorId { get; set; }
    public long? ContractId { get; set; }
    public long? MappingTemplateId { get; set; }
    [MaxLength(500)] public string? SourceRef { get; set; }
    public DateTime ReceivedAt { get; set; }
    [Required, MaxLength(20), AllowedValues("RECEIVED", "PARSED", "IN_REVIEW", "PUBLISHED", "REJECTED")] public string BatchStatus { get; set; } = "RECEIVED";
    public int? TotalRowCount { get; set; }
    public int? ErrorRowCount { get; set; }
    [MaxLength(4000)] public string? ErrorSummary { get; set; }
    public long? PublishedById { get; set; }
    public DateTime? PublishedAt { get; set; }
}
