namespace Trident.Crm.Models.Dtos;

public sealed class ContractRateMatch
{
    public long ContractRateId { get; set; }
    public long ContractId { get; set; }
    public string ContractNo { get; set; } = "";
    public long PartyId { get; set; }
    public string PartyName { get; set; } = "";
    public long ServiceTypeId { get; set; }
    public long? OriginLocationId { get; set; }
    public long? DestinationLocationId { get; set; }
    public long? EquipmentTypeId { get; set; }
    public string? WeightBreak { get; set; }
    public long ChargeCodeId { get; set; }
    public string ChargeCode { get; set; } = "";
    public string ChargeName { get; set; } = "";
    public string ChargeCategory { get; set; } = "";
    public string? ChargeSide { get; set; }
    public string? Description { get; set; }
    public string Basis { get; set; } = "";
    public string? RatePeriod { get; set; }
    public decimal Rate { get; set; }
    public long CurrencyId { get; set; }
    public string CurrencyCode { get; set; } = "";
    public decimal? MinAmount { get; set; }
    public DateTime? RateValidFrom { get; set; }
    public DateTime? RateValidTo { get; set; }
    public int? FreeDays { get; set; }
    public int? TransitDays { get; set; }
}

public sealed class RateSearchRequest
{
    public string ContractSide { get; set; } = "BUY";
    public long LegalEntityId { get; set; }
    public long? PartyId { get; set; }
    public long? ServiceTypeId { get; set; }
    public long? OriginId { get; set; }
    public long? DestinationId { get; set; }
    public long? EquipmentTypeId { get; set; }
    public DateTime? AsOf { get; set; }
}

public sealed record PublishBatchRequest(long ContractId);
public sealed record PublishBatchResult(int Published, int Errors);

/// <summary>A rate row as pushed by a carrier portal, email parser or Excel upload.</summary>
public sealed class InboundRateRow
{
    public string? ServiceCode { get; set; }
    public string? OriginCode { get; set; }
    public string? DestinationCode { get; set; }
    public string? EquipmentCode { get; set; }
    public string? WeightBreak { get; set; }
    public string? ChargeCode { get; set; }
    /// <summary>ORIGIN or DESTINATION, for charges raised at both ends (terminal handling).</summary>
    public string? ChargeSide { get; set; }
    public string? Description { get; set; }
    /// <summary>One value for the unit: an equipment code (40HC, 20GP, 3T) or a basis (KG, PER_BL). Fills EquipmentCode and Basis.</summary>
    public string? Uom { get; set; }
    public string? Basis { get; set; }
    public decimal? Rate { get; set; }
    public string? CurrencyCode { get; set; }
    public decimal? MinAmount { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public int? TransitDays { get; set; }
}

public sealed class InboundRateSheet
{
    public string? VendorCode { get; set; }
    public string? ContractNo { get; set; }
    public string? SourceRef { get; set; }
    public List<InboundRateRow> Rows { get; set; } = [];
}
