using System.Globalization;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.Business.Approval;

/// <summary>The part of a quotation one department answers for.</summary>
public sealed record DepartmentShare(long DepartmentId, string Name, string ScopeText, IReadOnlyList<ActivityMargin> Activities,
    decimal SellBase, decimal MarginBase);

/// <summary>Finds the department of every service on a quotation. No database access.</summary>
public static class DepartmentRouting
{
    /// <summary>
    /// One share per department over all options, because the customer sees them all. The amounts are those of the priced
    /// option, or of all its services when the department only appears in another option.
    /// </summary>
    public static List<DepartmentShare> Split(QuoteVersionBundle b, long? pricedOptionId, long legalEntityId, long quotationTypeId,
        IEnumerable<Department> departments, IReadOnlyCollection<DepartmentService> services, IReadOnlyDictionary<long, string> serviceNames)
    {
        var active = departments.Where(d => d.IsActive).ToDictionary(d => d.DepartmentId!.Value);
        var usable = services.Where(s => active.ContainsKey(s.DepartmentId)).ToList();
        var margins = QuoteCalculator.LegMargins(b);

        return b.Legs.OrderBy(l => l.SeqNo)
            .GroupBy(l => For(l, b.Legs, leg => leg.DepartmentId is { } own && active.ContainsKey(own) ? own : Usual(leg, usable, legalEntityId, quotationTypeId))
                ?? throw new BusinessRuleException($"No department answers for {serviceNames.GetValueOrDefault(l.ServiceTypeId, "one of the services")}. Choose the department on the service, or ask your administrator to set it under Master data > Departments."))
            .OrderBy(g => active[g.Key].SortNo).ThenBy(g => g.Key)
            .Select(g =>
            {
                var priced = g.Where(l => l.QuoteOptionId == pricedOptionId).ToList();
                var counted = (priced.Count > 0 ? priced : g.ToList()).Select(l => margins[l.QuoteLegId!.Value]).ToList();
                // each option is judged by itself, so a good margin in one does not hide a bad one in another
                var activities = g.GroupBy(l => (l.QuoteOptionId, l.ServiceTypeId))
                    .Select(x => new ActivityMargin(x.Key.ServiceTypeId, x.Sum(l => margins[l.QuoteLegId!.Value].SellBase), x.Sum(l => margins[l.QuoteLegId!.Value].MarginBase)))
                    .ToList();
                var scope = string.Join(", ", g.Select(l => $"{l.SeqNo}. {serviceNames.GetValueOrDefault(l.ServiceTypeId, "Service")}{AtCost(b, l, margins)}").Distinct());
                return new DepartmentShare(g.Key, active[g.Key].DepartmentName, scope, activities, counted.Sum(m => m.SellBase), counted.Sum(m => m.MarginBase));
            })
            .ToList();
    }

    /// <summary>
    /// Open-book provider costs are not in the sell and margin of a share, so the approver is told about them in the text.
    /// </summary>
    private static string AtCost(QuoteVersionBundle b, QuoteLeg leg, IReadOnlyDictionary<long, ActivityMargin> margins)
    {
        var cost = b.Version.PriceModel == PriceModel.OpenBook ? (leg.LegSellBase ?? 0m) - margins[leg.QuoteLegId!.Value].SellBase : 0m;
        return cost > 0 ? string.Create(CultureInfo.InvariantCulture, $" (provider costs of {cost:N2} passed on at cost)") : "";
    }

    /// <summary>The leg's own department, else that of the leg it serves, else that of the first leg that has one (documents, insurance).</summary>
    private static long? For(QuoteLeg leg, IReadOnlyCollection<QuoteLeg> legs, Func<QuoteLeg, long?> direct) =>
        direct(leg)
        ?? (legs.FirstOrDefault(l => l.QuoteLegId == leg.ParentLegId) is { } parent ? direct(parent) : null)
        ?? legs.OrderBy(l => l.QuoteOptionId != leg.QuoteOptionId).ThenBy(l => l.SeqNo).Select(direct).FirstOrDefault(d => d is not null);

    private static long? Usual(QuoteLeg leg, IEnumerable<DepartmentService> services, long legalEntityId, long quotationTypeId) =>
        services.Where(s => s.ServiceTypeId == leg.ServiceTypeId)
            .Where(s => s.QuotationTypeId is null || s.QuotationTypeId == quotationTypeId)
            .Where(s => s.LegalEntityId is null || s.LegalEntityId == legalEntityId)
            .OrderByDescending(s => s.QuotationTypeId is not null)
            .ThenByDescending(s => s.LegalEntityId is not null)
            .Select(s => (long?)s.DepartmentId)
            .FirstOrDefault();
}
