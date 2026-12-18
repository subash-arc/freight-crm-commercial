using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Services;
using Trident.Crm.Models.Dtos;
using Trident.Crm.Models.Rates;

namespace Trident.Crm.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/rates")]
public sealed class RatesController(RateService rates) : ControllerBase
{
    /// <summary>Contract rates in force for a lane: BUY to cost a quote leg, SELL for a customer contract.</summary>
    [HttpPost("search")]
    public Task<List<ContractRateMatch>> Search(RateSearchRequest req, CancellationToken ct) => rates.FindAsync(req, ct);

    /// <summary>Upload a vendor rate sheet (.xlsx). Columns follow the vendor's mapping template or the standard field names.</summary>
    [HttpPost("batches/upload")]
    [RequestSizeLimit(20_000_000)]
    public async Task<RateImportBatch> Upload([FromForm] IFormFile file, [FromForm] long legalEntityId, [FromForm] long? vendorId,
        [FromForm] long? templateId, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return await rates.UploadExcelAsync(stream, file.FileName, legalEntityId, vendorId, templateId, ct);
    }

    /// <summary>Publish the valid rows of a batch into a vendor (buy) contract.</summary>
    [HttpPost("batches/{batchId:long}/publish")]
    public Task<PublishBatchResult> Publish(long batchId, PublishBatchRequest req, CancellationToken ct) =>
        rates.PublishAsync(batchId, req.ContractId, ct);

    /// <summary>Standard column names for an upload without a mapping template.</summary>
    [HttpGet("upload-columns")]
    public IEnumerable<string> UploadColumns() => RateService.Fields;
}
