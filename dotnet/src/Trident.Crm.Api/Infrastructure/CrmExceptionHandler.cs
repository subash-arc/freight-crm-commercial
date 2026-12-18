using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Common;
using Trident.Crm.DataAccess.Core;

namespace Trident.Crm.Api.Infrastructure;

/// <summary>Maps business and database errors to RFC 7807 problem responses the React app can show as-is.</summary>
public sealed class CrmExceptionHandler(IProblemDetailsService problems, ILogger<CrmExceptionHandler> log) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            NotFoundException => (404, "Not found"),
            ForbiddenException => (403, "Not allowed"),
            BusinessRuleException => (422, "Rule violation"),
            CrmDataException { Kind: CrmDataErrorKind.NotFound } => (404, "Not found"),
            CrmDataException { Kind: CrmDataErrorKind.Conflict } => (409, "Changed by another user"),
            CrmDataException { Kind: CrmDataErrorKind.Frozen } => (409, "Quote version is locked"),
            CrmDataException { Kind: CrmDataErrorKind.Duplicate } => (409, "Duplicate"),
            CrmDataException { Kind: CrmDataErrorKind.InUse } => (409, "Record in use"),
            CrmDataException => (422, "Invalid data"),
            ArgumentException => (400, "Bad request"),
            _ => (500, "Unexpected error")
        };
        if (status == 500) log.LogError(ex, "Unhandled error on {Path}", ctx.Request.Path);

        ctx.Response.StatusCode = status;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = ctx,
            Exception = ex,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status == 500 ? "Something went wrong. The error has been logged." : ex.Message
            }
        });
    }
}
