using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>The empty mode-detail row a new leg starts with, by the service type's mode group.</summary>
public static class LegDetails
{
    public static object? For(ServiceType st, long legId, long versionId, string? direction) => st.ModeGroup switch
    {
        "AIR" => new LegAir { QuoteLegId = legId, QuoteVersionId = versionId, VolumetricDivisor = st.VolumetricDivisor ?? 6000m },
        "OCEAN" => new LegOcean { QuoteLegId = legId, QuoteVersionId = versionId },
        "ROAD" => new LegRoad { QuoteLegId = legId, QuoteVersionId = versionId },
        "RAIL" => new LegRail { QuoteLegId = legId, QuoteVersionId = versionId },
        "COURIER" => new LegCourier { QuoteLegId = legId, QuoteVersionId = versionId, ProductType = "PARCEL", VolumetricDivisor = st.VolumetricDivisor ?? 5000m },
        "CUSTOMS" => new LegCustoms
        {
            QuoteLegId = legId, QuoteVersionId = versionId,
            DeclarationType = direction switch { "EXPORT" => "EXPORT", "IMPORT" => "IMPORT", _ => "TRANSIT" },
            ImporterOfRecord = "CUSTOMER_CODE"
        },
        _ => null
    };
}
