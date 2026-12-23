using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.MasterData;

namespace Trident.Crm.Business.Services;

/// <summary>
/// Master lists loaded once per request. Fine for UAE/KSA volumes; swap for a distributed cache
/// with change notifications when the location and HS code lists grow large.
/// </summary>
public sealed class ReferenceData(IServiceProvider sp)
{
    private readonly Dictionary<Type, object> _cache = new();
    private readonly Dictionary<long, QuotationTypeSetup> _quotationTypes = new();

    public async Task<List<T>> AllAsync<T>(CancellationToken ct = default) where T : AuditedEntity, new()
    {
        if (_cache.TryGetValue(typeof(T), out var hit)) return (List<T>)hit;
        var repo = (ICrudRepository<T>)sp.GetService(typeof(ICrudRepository<T>))!;
        var list = await repo.ListAsync(activeOnly: false, ct: ct);
        _cache[typeof(T)] = list;
        return list;
    }

    /// <summary>Rows of a child master table (e.g. ENTITY_CURRENCY by legal entity).</summary>
    public Task<List<T>> ChildrenAsync<T>(long parentId, CancellationToken ct = default) where T : AuditedEntity, new() =>
        ((ICrudRepository<T>)sp.GetService(typeof(ICrudRepository<T>))!).ListAsync(parentId, ct: ct);

    /// <summary>A quotation type with its services and charge codes; Freight and customs when none is given.</summary>
    public async Task<QuotationTypeSetup> QuotationTypeAsync(long? id, CancellationToken ct = default)
    {
        var types = await AllAsync<QuotationType>(ct);
        var type = (id is null or 0 ? types.FirstOrDefault(t => t.TypeCode == QuotationTypeSetup.FreightCode) : types.FirstOrDefault(t => t.QuotationTypeId == id))
                   ?? throw new BusinessRuleException("Unknown quotation type.");
        var typeId = type.QuotationTypeId!.Value;
        if (_quotationTypes.TryGetValue(typeId, out var hit)) return hit;
        return _quotationTypes[typeId] = new QuotationTypeSetup(type,
            await ChildrenAsync<QuotationTypeService>(typeId, ct), await ChildrenAsync<QuotationTypeCharge>(typeId, ct));
    }

    public async Task<Dictionary<long, ServiceType>> ServiceTypesAsync(CancellationToken ct = default) =>
        (await AllAsync<ServiceType>(ct)).ToDictionary(s => s.ServiceTypeId!.Value);

    public async Task<Dictionary<string, ServiceType>> ServiceTypesByCodeAsync(CancellationToken ct = default) =>
        (await AllAsync<ServiceType>(ct)).ToDictionary(s => s.ServiceCode, StringComparer.OrdinalIgnoreCase);
}
