using Oracle.ManagedDataAccess.Client;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Quotes;

namespace Trident.Crm.DataAccess.Repositories;

/// <summary>Quote procedures beyond plain CRUD (CRM_QUOTE_PKG).</summary>
public interface IQuoteRepository
{
    Task<List<QuoteSearchRow>> SearchAsync(QuoteSearchFilter f, CancellationToken ct = default);
    Task<QuoteVersionBundle?> GetVersionBundleAsync(long versionId, CancellationToken ct = default);
    Task<long> CloneVersionAsync(long sourceVersionId, int newVersionNo, string reason, long userId, CancellationToken ct = default);
    Task SetVersionStatusAsync(long versionId, string status, string? approvalStatus, string? sentTo, string? remarks, long userId, CancellationToken ct = default);
    Task SetHeaderStatusAsync(long headerId, string? status, long? currentVersionId, long? approvedVersionId, string? lostReason,
        string? lostRemarks, string? competitor, string? cancelReason, string? handoverJobRef, string? remarks, long userId, CancellationToken ct = default);
    Task UpdateVersionTotalsAsync(QuoteVersion totals, long userId, CancellationToken ct = default);
    Task<List<PendingApprovalRow>> ListPendingApprovalsAsync(CancellationToken ct = default);
    Task<List<VersionToExpireRow>> ListVersionsToExpireAsync(long legalEntityId, DateTime asOf, CancellationToken ct = default);
}

public sealed class QuoteRepository(IDbSession session) : RepositoryBase(session), IQuoteRepository
{
    private const string Pkg = "CRM_QUOTE_PKG.";

    public Task<List<QuoteSearchRow>> SearchAsync(QuoteSearchFilter f, CancellationToken ct = default) =>
        QueryAsync<QuoteSearchRow>(Pkg + "SEARCH_QUOTES", c =>
        {
            c.In("p_legal_entity_id", f.LegalEntityId);
            c.In("p_customer_id", f.CustomerId);
            c.In("p_header_status", f.HeaderStatus);
            c.In("p_owner_user_id", f.OwnerUserId);
            c.In("p_text", string.IsNullOrWhiteSpace(f.Text) ? null : f.Text.Trim());
            c.In("p_from_date", f.FromDate);
            c.In("p_to_date", f.ToDate);
            c.In("p_quotation_type_id", f.QuotationTypeId);
        }, ct);

    public async Task<QuoteVersionBundle?> GetVersionBundleAsync(long versionId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "GET_VERSION_BUNDLE", ct);
        cmd.In("p_quote_version_id", versionId);
        string[] names = ["version", "options", "cargo", "legs", "air", "ocean", "road", "rail", "customs",
                          "customs_lines", "courier", "warehouse", "equipment", "charges", "terms", "approvals"];
        var p = names.ToDictionary(n => n, n => cmd.Cursor($"p_{n}_cur"));
        await ExecuteAsync(cmd, ct);

        var version = (await ReadCursorAsync<QuoteVersion>(p["version"], ct)).FirstOrDefault();
        if (version is null) return null;
        return new QuoteVersionBundle
        {
            Version = version,
            Options = await ReadCursorAsync<QuoteOption>(p["options"], ct),
            Cargo = await ReadCursorAsync<QuoteCargoLine>(p["cargo"], ct),
            Legs = await ReadCursorAsync<QuoteLeg>(p["legs"], ct),
            Air = await ReadCursorAsync<LegAir>(p["air"], ct),
            Ocean = await ReadCursorAsync<LegOcean>(p["ocean"], ct),
            Road = await ReadCursorAsync<LegRoad>(p["road"], ct),
            Rail = await ReadCursorAsync<LegRail>(p["rail"], ct),
            Customs = await ReadCursorAsync<LegCustoms>(p["customs"], ct),
            CustomsLines = await ReadCursorAsync<LegCustomsLine>(p["customs_lines"], ct),
            Courier = await ReadCursorAsync<LegCourier>(p["courier"], ct),
            Warehouse = await ReadCursorAsync<LegWarehouse>(p["warehouse"], ct),
            Equipment = await ReadCursorAsync<LegEquipment>(p["equipment"], ct),
            Charges = await ReadCursorAsync<QuoteCharge>(p["charges"], ct),
            Terms = await ReadCursorAsync<QuoteTerm>(p["terms"], ct),
            Approvals = await ReadCursorAsync<QuoteApproval>(p["approvals"], ct)
        };
    }

    public async Task<long> CloneVersionAsync(long sourceVersionId, int newVersionNo, string reason, long userId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "CLONE_VERSION", ct);
        cmd.In("p_source_version_id", sourceVersionId);
        cmd.In("p_new_version_no", newVersionNo);
        cmd.In("p_revision_reason", reason);
        cmd.In("p_user_id", userId);
        var id = cmd.Out("p_new_version_id", OracleDbType.Int64);
        await ExecuteAsync(cmd, ct);
        return id.AsLong()!.Value;
    }

    public async Task SetVersionStatusAsync(long versionId, string status, string? approvalStatus, string? sentTo,
        string? remarks, long userId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "SET_VERSION_STATUS", ct);
        cmd.In("p_quote_version_id", versionId);
        cmd.In("p_version_status", status);
        cmd.In("p_approval_status", approvalStatus);
        cmd.In("p_sent_to", sentTo);
        cmd.In("p_remarks", remarks);
        cmd.In("p_user_id", userId);
        await ExecuteAsync(cmd, ct);
    }

    public async Task SetHeaderStatusAsync(long headerId, string? status, long? currentVersionId, long? approvedVersionId,
        string? lostReason, string? lostRemarks, string? competitor, string? cancelReason, string? handoverJobRef, string? remarks, long userId,
        CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "SET_HEADER_STATUS", ct);
        cmd.In("p_quote_header_id", headerId);
        cmd.In("p_header_status", status);
        cmd.In("p_current_version_id", currentVersionId);
        cmd.In("p_approved_version_id", approvedVersionId);
        cmd.In("p_lost_reason", lostReason);
        cmd.In("p_lost_remarks", lostRemarks);
        cmd.In("p_competitor_name", competitor);
        cmd.In("p_cancel_reason", cancelReason);
        cmd.In("p_handover_job_ref", handoverJobRef);
        cmd.In("p_remarks", remarks);
        cmd.In("p_user_id", userId);
        await ExecuteAsync(cmd, ct);
    }

    public async Task UpdateVersionTotalsAsync(QuoteVersion v, long userId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync(Pkg + "UPDATE_VERSION_TOTALS", ct);
        cmd.In("p_quote_version_id", v.QuoteVersionId);
        cmd.In("p_total_buy_base", v.TotalBuyBase);
        cmd.In("p_total_sell_base", v.TotalSellBase);
        cmd.In("p_total_pass_through_base", v.TotalPassThroughBase);
        cmd.In("p_margin_base", v.MarginBase);
        cmd.In("p_margin_pct", v.MarginPct);
        cmd.In("p_total_sell_quote_ccy", v.TotalSellQuoteCcy);
        cmd.In("p_total_tax_quote_ccy", v.TotalTaxQuoteCcy);
        cmd.In("p_monthly_sell_quote_ccy", v.MonthlySellQuoteCcy);
        cmd.In("p_one_off_sell_quote_ccy", v.OneOffSellQuoteCcy);
        cmd.In("p_selected_option_id", v.SelectedOptionId);
        cmd.In("p_user_id", userId);
        await ExecuteAsync(cmd, ct);
    }

    public Task<List<PendingApprovalRow>> ListPendingApprovalsAsync(CancellationToken ct = default) =>
        QueryAsync<PendingApprovalRow>(Pkg + "LIST_PENDING_APPROVALS", _ => { }, ct);

    public Task<List<VersionToExpireRow>> ListVersionsToExpireAsync(long legalEntityId, DateTime asOf, CancellationToken ct = default) =>
        QueryAsync<VersionToExpireRow>(Pkg + "LIST_VERSIONS_TO_EXPIRE", c =>
        {
            c.In("p_legal_entity_id", legalEntityId);
            c.In("p_as_of", asOf);
        }, ct);
}
