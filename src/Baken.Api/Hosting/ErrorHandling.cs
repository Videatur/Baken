using Baken.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Baken.Api.Hosting;

/// <summary>
/// Translates the exceptions a user can do something about into problem details with a readable
/// message. Everything else becomes a 500 without details, so nothing internal leaks out.
/// </summary>
public sealed class KnownExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (Describe(exception) is not var (status, detail))
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = status, Detail = detail },
        });
    }

    private const string ConflictMessage = "Someone else changed this in the meantime. Reload the page and try again.";

    // SQL Server's error numbers for a duplicate key in a unique index and in a unique constraint.
    private const int DuplicateKeyInIndex = 2601;
    private const int DuplicateKeyInConstraint = 2627;

    private static (int Status, string Detail)? Describe(Exception exception) => exception switch
    {
        DomainException => (StatusCodes.Status400BadRequest, exception.Message),
        BadHttpRequestException badRequest => (badRequest.StatusCode, "The request could not be read."),
        DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, ConflictMessage),
        DbUpdateException { InnerException: SqlException { Number: DuplicateKeyInIndex or DuplicateKeyInConstraint } } =>
            (StatusCodes.Status409Conflict, ConflictMessage),
        _ => null,
    };
}
