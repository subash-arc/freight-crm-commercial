using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Trident.Crm.Business.Common;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Services;

/// <summary>The mode-detail row of a leg (air, ocean, road, rail, courier, warehouse, customs), chosen by the service type's mode group.</summary>
public static class LegDetails
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // worked out from the cargo of one shipment
    private static readonly HashSet<string> ShipmentFields =
        ["ActualWeightKg", "VolumeWeightKg", "ChargeableWeightKg", "RevenueTons", "WeightBreak", "HsLineCount"];
    // belong to one customer
    private static readonly HashSet<string> CustomerFields = ["CustomerImporterCode", "BrokerAuthRef"];

    /// <summary>The empty detail row a new leg starts with.</summary>
    public static object? For(ServiceType st, long legId, long versionId, string? direction) => st.ModeGroup switch
    {
        "AIR" => new LegAir { QuoteLegId = legId, QuoteVersionId = versionId, VolumetricDivisor = st.VolumetricDivisor ?? 6000m },
        "OCEAN" => new LegOcean { QuoteLegId = legId, QuoteVersionId = versionId },
        "ROAD" => new LegRoad { QuoteLegId = legId, QuoteVersionId = versionId },
        "RAIL" => new LegRail { QuoteLegId = legId, QuoteVersionId = versionId },
        "COURIER" => new LegCourier { QuoteLegId = legId, QuoteVersionId = versionId, ProductType = "PARCEL", VolumetricDivisor = st.VolumetricDivisor ?? 5000m },
        "WAREHOUSE" => new LegWarehouse { QuoteLegId = legId, QuoteVersionId = versionId },
        "CUSTOMS" => new LegCustoms
        {
            QuoteLegId = legId, QuoteVersionId = versionId,
            DeclarationType = direction switch { "EXPORT" => "EXPORT", "IMPORT" => "IMPORT", _ => "TRANSIT" },
            ImporterOfRecord = "CUSTOMER_CODE"
        },
        _ => null
    };

    /// <summary>The reusable fields of a detail row as template JSON; null when nothing is filled in.</summary>
    public static string? ToTemplateJson(object? detail, bool keepCustomerFields)
    {
        if (detail is null) return null;
        var o = new JsonObject();
        foreach (var p in TemplateFields(detail.GetType()).Where(p => keepCustomerFields || !CustomerFields.Contains(p.Name)))
            if (p.GetValue(detail) is { } value and not false)
                o[JsonNamingPolicy.CamelCase.ConvertName(p.Name)] = JsonSerializer.SerializeToNode(value, Json);
        return o.Count == 0 ? null : o.ToJsonString(Json);
    }

    /// <summary>
    /// Writes the fields given in the template JSON over a new detail row. Fields that a template may not carry are ignored;
    /// a value of the wrong kind is refused.
    /// </summary>
    public static void ApplyTemplateJson(object detail, string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;
        try
        {
            var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json, Json) ?? [];
            var fields = TemplateFields(detail.GetType()).ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var (name, value) in values)
                if (value.ValueKind != JsonValueKind.Null && fields.TryGetValue(name, out var p))
                    p.SetValue(detail, value.Deserialize(p.PropertyType, Json));
        }
        catch (JsonException)
        {
            throw new BusinessRuleException("The service details of the template are not valid.");
        }
    }

    private static IEnumerable<PropertyInfo> TemplateFields(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.DeclaringType != typeof(AuditedEntity) && p.GetCustomAttribute<CrmKeyAttribute>() is null)
            .Where(p => p.Name is not ("QuoteLegId" or "QuoteVersionId") && !ShipmentFields.Contains(p.Name));
}
