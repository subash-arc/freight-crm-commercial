using Trident.Crm.DataAccess.Core;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.DataAccess.Repositories;

/// <summary>Template procedures beyond plain CRUD (CRM_TEMPLATE_PKG).</summary>
public interface ITemplateRepository
{
    Task<TemplateBundle?> GetBundleAsync(long templateId, CancellationToken ct = default);
    /// <summary>Remove all legs, equipment, charges and terms so the new content can be saved.</summary>
    Task ClearContentAsync(long templateId, long userId, CancellationToken ct = default);
}

public sealed class TemplateRepository(IDbSession session) : RepositoryBase(session), ITemplateRepository
{
    private const string Pkg = "CRM_TEMPLATE_PKG.";

    public async Task<TemplateBundle?> GetBundleAsync(long templateId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "GET_TEMPLATE_BUNDLE", ct);
        cmd.In("p_quote_template_id", templateId);
        string[] names = ["template", "legs", "equipment", "charges", "terms"];
        var p = names.ToDictionary(n => n, n => cmd.Cursor($"p_{n}_cur"));
        await ExecuteAsync(cmd, ct);

        var template = (await ReadCursorAsync<QuoteTemplate>(p["template"], ct)).FirstOrDefault();
        if (template is null) return null;
        var legs = await ReadCursorAsync<TemplateLeg>(p["legs"], ct);
        var equipment = (await ReadCursorAsync<TemplateEquipment>(p["equipment"], ct)).ToLookup(e => e.TemplateLegId);
        var charges = (await ReadCursorAsync<TemplateCharge>(p["charges"], ct)).ToLookup(c => c.TemplateLegId);
        return new TemplateBundle
        {
            Template = template,
            Legs = legs.Select(l => new TemplateLegBundle
            {
                Leg = l,
                Equipment = equipment[l.TemplateLegId!.Value].ToList(),
                Charges = charges[l.TemplateLegId!.Value].ToList()
            }).ToList(),
            Terms = await ReadCursorAsync<TemplateTerm>(p["terms"], ct)
        };
    }

    public async Task ClearContentAsync(long templateId, long userId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "CLEAR_TEMPLATE_CONTENT", ct);
        cmd.In("p_quote_template_id", templateId);
        cmd.In("p_user_id", userId);
        await ExecuteAsync(cmd, ct);
    }
}
