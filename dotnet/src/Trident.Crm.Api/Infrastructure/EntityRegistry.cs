using System.Reflection;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Api.Infrastructure;

/// <summary>
/// The tables reachable through /api/entities/{route}. Routes are the table names in kebab case
/// (CRM_CHARGE_CODE → charge-code). Quote tables are excluded on purpose: they have their own workflow API.
/// </summary>
public static class EntityRegistry
{
    private static readonly Dictionary<string, EntityWriteAccess> AccessByArea = new()
    {
        ["MasterData"] = EntityWriteAccess.Admin,
        ["Security"] = EntityWriteAccess.Admin,
        ["Integration"] = EntityWriteAccess.Admin,
        ["Parties"] = EntityWriteAccess.AnyUser,
        ["Rates"] = EntityWriteAccess.Supervisor
    };

    // read-only through this API (written by services or procedures)
    private static readonly HashSet<string> ReadOnly = ["WEBHOOK_EVENT", "WEBHOOK_DELIVERY", "INBOUND_MESSAGE", "RATE_IMPORT_BATCH", "RATE_IMPORT_ROW"];
    // admin-only reads (secrets)
    public static readonly HashSet<string> AdminRead = ["WEBHOOK_SUBSCRIPTION"];

    public static readonly IReadOnlyDictionary<string, EntityRegistration> All = Build();

    public static bool IsReadOnly(EntityRegistration r) => ReadOnly.Contains(r.Type.GetCustomAttribute<CrmTableAttribute>()!.Name);
    public static CrmTableAttribute Table(EntityRegistration r) => r.Type.GetCustomAttribute<CrmTableAttribute>()!;

    private static Dictionary<string, EntityRegistration> Build()
    {
        var types = typeof(AuditedEntity).Assembly.GetTypes()
            .Where(t => t.GetCustomAttribute<CrmTableAttribute>() is not null);
        var result = new Dictionary<string, EntityRegistration>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in types)
        {
            var area = t.Namespace!.Split('.').Last();
            if (!AccessByArea.TryGetValue(area, out var access)) continue; // Quotes
            var route = t.GetCustomAttribute<CrmTableAttribute>()!.Name.ToLowerInvariant().Replace('_', '-');
            result[route] = new EntityRegistration(route, t, access);
        }
        return result;
    }
}
