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
    /// <summary>Permission function per area (model namespace); null = administrators only. Areas not listed are not reachable.</summary>
    private static readonly Dictionary<string, string?> FunctionByArea = new()
    {
        ["MasterData"] = AppFunctions.MasterData,
        ["Security"] = null,
        ["Integration"] = null,
        ["Parties"] = AppFunctions.Party,
        ["Rates"] = AppFunctions.Contract
    };

    // tables that follow another function than the rest of their area
    private static readonly Dictionary<string, string?> FunctionByTable = new()
    {
        ["ROLE"] = null,
        ["MARGIN_POLICY"] = AppFunctions.MarginRule,
        ["APPROVAL_RULE"] = AppFunctions.MarginRule,
        ["DEPARTMENT"] = AppFunctions.MarginRule,
        ["DEPARTMENT_SERVICE"] = AppFunctions.MarginRule,
        ["DELEGATION_RULE"] = AppFunctions.MarginRule,
        ["LEAD"] = AppFunctions.Lead,
        ["OPPORTUNITY"] = AppFunctions.Lead,
        ["ACTIVITY"] = AppFunctions.Lead,
        ["RATE_IMPORT_BATCH"] = AppFunctions.SupplierRate,
        ["RATE_IMPORT_ROW"] = AppFunctions.SupplierRate
    };

    // tables that need the permission to read as well: prices, leads, and webhook secrets and payloads
    private static readonly HashSet<string> GuardedReads =
        ["CONTRACT", "CONTRACT_RATE", "VENDOR_RFQ", "VENDOR_RFQ_REPLY", "RATE_IMPORT_BATCH", "RATE_IMPORT_ROW", "LEAD", "OPPORTUNITY", "ACTIVITY",
         "WEBHOOK_SUBSCRIPTION", "WEBHOOK_EVENT", "WEBHOOK_DELIVERY", "INBOUND_MESSAGE"];

    // read-only through this API (written by services or procedures)
    private static readonly HashSet<string> ReadOnly =
        ["WEBHOOK_EVENT", "WEBHOOK_DELIVERY", "INBOUND_MESSAGE", "RATE_IMPORT_BATCH", "RATE_IMPORT_ROW"];

    // the permission table has its own API
    private static readonly HashSet<string> Excluded = ["APP_FUNCTION", "ROLE_PERMISSION"];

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
            if (!FunctionByArea.TryGetValue(area, out var function)) continue; // Quotes
            var name = t.GetCustomAttribute<CrmTableAttribute>()!.Name;
            if (Excluded.Contains(name)) continue;
            if (FunctionByTable.TryGetValue(name, out var own)) function = own;
            var route = name.ToLowerInvariant().Replace('_', '-');
            result[route] = new EntityRegistration(route, t, function, GuardedReads.Contains(name));
        }
        return result;
    }
}
