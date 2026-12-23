// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Rates;

[CrmTable("CRM_RATE_IMPORT_ROW", "CRM_RATE_PKG", "RATE_IMPORT_ROW", Parent = "RATE_IMPORT_BATCH_ID", Deletable = true)]
public partial class RateImportRow : AuditedEntity
{
    [CrmKey] public long? RateImportRowId { get; set; }
    public long RateImportBatchId { get; set; }
    public int RowNo { get; set; }
    [Clob] public string? RawDataJson { get; set; }
    [MaxLength(20)] public string? ServiceCode { get; set; }
    [MaxLength(10)] public string? OriginCode { get; set; }
    [MaxLength(10)] public string? DestinationCode { get; set; }
    [MaxLength(10)] public string? EquipmentCode { get; set; }
    [MaxLength(10)] public string? WeightBreak { get; set; }
    [MaxLength(20)] public string? ChargeCode { get; set; }
    [MaxLength(20)] public string? ChargeSide { get; set; }
    [MaxLength(300)] public string? Description { get; set; }
    [MaxLength(30)] public string? Basis { get; set; }
    public decimal? Rate { get; set; }
    [MaxLength(3)] public string? CurrencyCode { get; set; }
    public decimal? MinAmount { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public int? TransitDays { get; set; }
    [Required, MaxLength(20), AllowedValues("VALID", "ERROR", "PUBLISHED")] public string RowStatus { get; set; } = "VALID";
    [MaxLength(1000)] public string? ErrorText { get; set; }
}
