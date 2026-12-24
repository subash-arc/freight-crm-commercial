using System.Text.Json;
using ClosedXML.Excel;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Events;
using Trident.Crm.Business.Pricing;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.DataAccess.Repositories;
using Trident.Crm.Models.Common;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.MasterData;
using Trident.Crm.Models.Parties;
using Trident.Crm.Models.Rates;

namespace Trident.Crm.Business.Services;

/// <summary>
/// Buy-rate intake from every source (Excel upload, carrier portal or email parser via webhook, manual) into a
/// reviewable batch, then publication into a vendor contract; and rate lookup for quote legs.
/// </summary>
public sealed class RateService(
    IDbSession db,
    ICurrentUserAccessor currentUser,
    IRateRepository rates,
    IMasterRepository master,
    ICrudRepository<RateImportBatch> batches,
    ICrudRepository<RateImportRow> rows,
    ICrudRepository<RateMappingTemplate> templates,
    ICrudRepository<Contract> contracts,
    ICrudRepository<Party> parties,
    ReferenceData refData,
    IEventPublisher events,
    IEntityClock clock)
{
    /// <summary>Column names accepted in an upload when the vendor has no mapping template.</summary>
    public static readonly string[] Fields =
        ["SERVICE_CODE", "ORIGIN_CODE", "DESTINATION_CODE", "CHARGE_CODE", "CHARGE_SIDE", "DESCRIPTION", "UOM", "EQUIPMENT_CODE", "BASIS",
         "WEIGHT_BREAK", "RATE", "CURRENCY_CODE", "MIN_AMOUNT", "VALID_FROM", "VALID_TO", "TRANSIT_DAYS"];

    public async Task<List<ContractRateMatch>> FindAsync(RateSearchRequest req, CancellationToken ct = default)
    {
        (await currentUser.GetAsync(ct)).Require(AppFunctions.Contract, PermissionAction.View, req.LegalEntityId);
        return await rates.FindContractRatesAsync(req, ct);
    }

    public async Task<RateImportBatch> UploadExcelAsync(Stream file, string fileName, long legalEntityId, long? vendorId,
        long? templateId, CancellationToken ct = default)
    {
        (await currentUser.GetAsync(ct)).Require(AppFunctions.SupplierRate, PermissionAction.Create, legalEntityId);
        var template = templateId is null ? null : await templates.GetAsync(templateId.Value, ct);
        var map = ColumnMap(template);
        var parsed = new List<InboundRateRow>();
        var raw = new List<string>();

        using (var wb = new XLWorkbook(file))
        {
            var ws = template?.SheetName is { Length: > 0 } sheet ? wb.Worksheet(sheet) : wb.Worksheet(1);
            var headerRow = template?.HeaderRowNo ?? 1;
            var headers = ws.Row(headerRow).CellsUsed().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
            int? Col(string field) => map.TryGetValue(field, out var h) && headers.TryGetValue(h, out var n) ? n : null;

            foreach (var row in ws.RowsUsed().Where(r => r.RowNumber() > headerRow))
            {
                string? S(string f) => Col(f) is { } n ? NullIfEmpty(row.Cell(n).GetString()) : null;
                decimal? D(string f) => Col(f) is { } n && row.Cell(n).TryGetValue<decimal>(out var d) ? d : null;
                DateTime? T(string f) => Col(f) is { } n && row.Cell(n).TryGetValue<DateTime>(out var d) ? d : null;
                parsed.Add(new InboundRateRow
                {
                    ServiceCode = S("SERVICE_CODE"),
                    OriginCode = S("ORIGIN_CODE"), DestinationCode = S("DESTINATION_CODE"), EquipmentCode = S("EQUIPMENT_CODE"),
                    WeightBreak = S("WEIGHT_BREAK"), ChargeCode = S("CHARGE_CODE"), ChargeSide = S("CHARGE_SIDE"),
                    Description = S("DESCRIPTION"), Uom = S("UOM"), Basis = S("BASIS"), Rate = D("RATE"),
                    CurrencyCode = S("CURRENCY_CODE"), MinAmount = D("MIN_AMOUNT"), ValidFrom = T("VALID_FROM"), ValidTo = T("VALID_TO"),
                    TransitDays = (int?)D("TRANSIT_DAYS")
                });
                raw.Add(JsonSerializer.Serialize(row.CellsUsed().ToDictionary(c => c.Address.ColumnLetter, c => c.GetString())));
            }
        }
        return await CreateBatchAsync(legalEntityId, "EXCEL_UPLOAD", vendorId, null, templateId, fileName, parsed, raw, ct);
    }

    /// <summary>Rate sheet pushed by a carrier portal integration or an email parser (inbound webhook).</summary>
    public async Task<RateImportBatch> ReceiveSheetAsync(long legalEntityId, string sourceType, InboundRateSheet sheet, CancellationToken ct = default)
    {
        long? vendorId = null;
        if (!string.IsNullOrEmpty(sheet.VendorCode))
            vendorId = (await parties.ListAsync(ct: ct)).FirstOrDefault(p => p.PartyCode == sheet.VendorCode)?.PartyId;
        long? contractId = null;
        if (!string.IsNullOrEmpty(sheet.ContractNo))
            contractId = (await contracts.ListAsync(ct: ct)).FirstOrDefault(c => c.ContractNo == sheet.ContractNo)?.ContractId;
        var raw = sheet.Rows.Select(r => JsonSerializer.Serialize(r, OutboxEventPublisher.Json)).ToList();
        return await CreateBatchAsync(legalEntityId, sourceType, vendorId, contractId, null, sheet.SourceRef, sheet.Rows, raw, ct);
    }

    private async Task<RateImportBatch> CreateBatchAsync(long legalEntityId, string sourceType, long? vendorId, long? contractId,
        long? templateId, string? sourceRef, List<InboundRateRow> parsed, List<string> raw, CancellationToken ct)
    {
        var user = await currentUser.GetAsync(ct);
        var equipment = await refData.AllAsync<EquipmentType>(ct);
        return await db.InTransactionAsync(async () =>
        {
            var batch = await batches.SaveAsync(new RateImportBatch
            {
                BatchNo = await master.NextDocNoAsync(legalEntityId, "RATE_BATCH", user.UserId, ct),
                SourceType = sourceType, VendorId = vendorId, ContractId = contractId, MappingTemplateId = templateId,
                SourceRef = sourceRef, ReceivedAt = clock.Now, BatchStatus = "IN_REVIEW", TotalRowCount = parsed.Count
            }, user.UserId, ct);

            var errors = 0;
            for (var i = 0; i < parsed.Count; i++)
            {
                var p = parsed[i];
                var unit = string.IsNullOrWhiteSpace(p.Uom) ? null : ChargeUnits.Parse(p.Uom, equipment);
                var problem = !string.IsNullOrWhiteSpace(p.Uom) && unit is null ? $"Unknown unit {p.Uom}" : p.Rate is null ? "Rate missing" : p.ChargeCode is null ? "Charge code missing"
                    : p.CurrencyCode is null ? "Currency missing" : p.ServiceCode is null ? "Service missing" : null;
                if (problem is not null) errors++;
                await rows.SaveAsync(new RateImportRow
                {
                    RateImportBatchId = batch.RateImportBatchId!.Value, RowNo = i + 1, RawDataJson = raw.ElementAtOrDefault(i),
                    ServiceCode = p.ServiceCode?.ToUpperInvariant(), OriginCode = p.OriginCode?.ToUpperInvariant(),
                    DestinationCode = p.DestinationCode?.ToUpperInvariant(), EquipmentCode = (unit?.EquipmentCode ?? p.EquipmentCode)?.ToUpperInvariant(),
                    WeightBreak = p.WeightBreak, ChargeCode = p.ChargeCode?.ToUpperInvariant(),
                    ChargeSide = Cut(p.ChargeSide?.Trim().ToUpperInvariant(), 20), Description = Cut(p.Description, 300),
                    Basis = (unit?.Basis ?? p.Basis)?.ToUpperInvariant(),
                    Rate = p.Rate, CurrencyCode = p.CurrencyCode?.ToUpperInvariant(), MinAmount = p.MinAmount,
                    ValidFrom = p.ValidFrom, ValidTo = p.ValidTo, TransitDays = p.TransitDays,
                    RowStatus = problem is null ? "VALID" : "ERROR", ErrorText = problem
                }, user.UserId, ct);
            }
            batch.ErrorRowCount = errors;
            await batches.SaveAsync(batch, user.UserId, ct);
            await events.PublishAsync(CrmEvents.RateBatchReceived, "RATE_BATCH", batch.RateImportBatchId!.Value,
                new { batch.BatchNo, sourceType, vendorId, rows = parsed.Count, errors }, user.UserId, ct);
            return batch;
        }, ct);
    }

    public async Task<PublishBatchResult> PublishAsync(long batchId, long contractId, CancellationToken ct = default)
    {
        var user = await currentUser.GetAsync(ct);
        user.Require(AppFunctions.SupplierRate, PermissionAction.Approve);
        return await db.InTransactionAsync(async () =>
        {
            var contract = await contracts.GetAsync(contractId, ct) ?? throw new NotFoundException("Contract not found.");
            user.Require(AppFunctions.SupplierRate, PermissionAction.Approve, contract.LegalEntityId);
            if (contract.ContractSide != "BUY") throw new BusinessRuleException("Rate files are published into vendor (buy) contracts.");
            if (contract.ContractStatus is "EXPIRED" or "SUPERSEDED" or "CANCELLED")
                throw new BusinessRuleException($"Contract {contract.ContractNo} is {contract.ContractStatus.ToLowerInvariant()}.");
            var result = await rates.PublishImportBatchAsync(batchId, contractId, user.UserId, ct);
            await events.PublishAsync(CrmEvents.RateBatchPublished, "RATE_BATCH", batchId,
                new { batchId, contractId, contract.ContractNo, result.Published, result.Errors }, user.UserId, ct);
            return result;
        }, ct);
    }

    /// <summary>Daily: active contracts of the legal entity inside their notice period become EXPIRING (renewal reminder).</summary>
    public async Task<int> FlagExpiringContractsAsync(long legalEntityId, long systemUserId, CancellationToken ct = default)
    {
        var due = (await contracts.ListAsync(ct: ct))
            .Where(c => c.LegalEntityId == legalEntityId && c.ContractStatus == "ACTIVE" && c.ValidTo <= clock.Today.AddDays(c.NoticeDays)).ToList();
        foreach (var c in due)
        {
            await db.InTransactionAsync(async () =>
            {
                c.ContractStatus = "EXPIRING";
                await contracts.SaveAsync(c, systemUserId, ct);
                await events.PublishAsync(CrmEvents.ContractExpiring, "CONTRACT", c.ContractId!.Value,
                    new { c.ContractNo, c.ContractSide, c.PartyId, c.ValidTo, c.AutoRenew }, systemUserId, ct);
            }, ct);
        }
        return due.Count;
    }

    private static Dictionary<string, string> ColumnMap(RateMappingTemplate? t)
    {
        // template JSON: { "RATE": "40HC Rate", "ORIGIN_CODE": "POL", ... }; default: header text equals field name
        var map = Fields.ToDictionary(f => f, f => f, StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(t?.ColumnMapJson))
        {
            var custom = JsonSerializer.Deserialize<Dictionary<string, string>>(t.ColumnMapJson) ?? [];
            foreach (var (k, v) in custom) map[k] = v;
        }
        return map;
    }

    private static string? Cut(string? s, int max) => s is null || s.Length <= max ? s : s[..max];

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
