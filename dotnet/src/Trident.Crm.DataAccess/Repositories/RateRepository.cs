using Oracle.ManagedDataAccess.Client;
using Trident.Crm.DataAccess.Core;
using Trident.Crm.Models.Dtos;

namespace Trident.Crm.DataAccess.Repositories;

public interface IRateRepository
{
    Task<List<ContractRateMatch>> FindContractRatesAsync(RateSearchRequest r, CancellationToken ct = default);
    Task<PublishBatchResult> PublishImportBatchAsync(long batchId, long contractId, long userId, CancellationToken ct = default);
}

public sealed class RateRepository(IDbSession session) : RepositoryBase(session), IRateRepository
{
    public Task<List<ContractRateMatch>> FindContractRatesAsync(RateSearchRequest r, CancellationToken ct = default) =>
        QueryAsync<ContractRateMatch>("CRM_RATE_PKG.FIND_CONTRACT_RATES", c =>
        {
            c.In("p_contract_side", r.ContractSide);
            c.In("p_legal_entity_id", r.LegalEntityId);
            c.In("p_party_id", r.PartyId);
            c.In("p_service_type_id", r.ServiceTypeId);
            c.In("p_origin_id", r.OriginId);
            c.In("p_destination_id", r.DestinationId);
            c.In("p_equipment_type_id", r.EquipmentTypeId);
            // empty = today in the session's legal entity
            c.In("p_as_of", r.AsOf);
        }, ct);

    public async Task<PublishBatchResult> PublishImportBatchAsync(long batchId, long contractId, long userId, CancellationToken ct = default)
    {
        await using var cmd = await Session.CreateProcedureAsync("CRM_RATE_PKG.PUBLISH_IMPORT_BATCH", ct);
        cmd.In("p_rate_import_batch_id", batchId);
        cmd.In("p_contract_id", contractId);
        cmd.In("p_user_id", userId);
        var pub = cmd.Out("p_published_count", OracleDbType.Int32);
        var err = cmd.Out("p_error_count", OracleDbType.Int32);
        await ExecuteAsync(cmd, ct);
        return new PublishBatchResult((int)(pub.AsLong() ?? 0), (int)(err.AsLong() ?? 0));
    }
}
