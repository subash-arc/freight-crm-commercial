// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.Quotes;

[CrmTable("CRM_LEG_WAREHOUSE", "CRM_QUOTE_PKG", "LEG_WAREHOUSE", Parent = "QUOTE_LEG_ID", Deletable = true)]
public partial class LegWarehouse : AuditedEntity
{
    [CrmKey] public long? LegWarehouseId { get; set; }
    public long QuoteLegId { get; set; }
    public long QuoteVersionId { get; set; }
    public long? LocationId { get; set; }
    [Required, MaxLength(20), AllowedValues("AMBIENT", "TEMP_CONTROLLED", "DANGEROUS_GOODS", "OPEN_YARD")] public string StorageType { get; set; } = "AMBIENT";
    [Required, MaxLength(20), AllowedValues("SHARED", "DEDICATED")] public string SpaceType { get; set; } = "SHARED";
    public decimal? AreaSqm { get; set; }
    public int? PalletPositions { get; set; }
    public int? SkuCount { get; set; }
    [MaxLength(100)] public string? OperatingHours { get; set; }
    public bool IntegrationRequired { get; set; }
    public decimal? MinMonthlyAmount { get; set; }
}
