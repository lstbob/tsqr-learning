using Microsoft.AspNetCore.Diagnostics;
using TSQR.Common.WebApi;

namespace TSQR.Learning.WebApi;

// TSQR.Common.WebApi 1.4.0 writes its problem details with WriteAsJsonAsync, which resets the content type to application/json.
public sealed class ProblemJsonExceptionHandler(ILogger<TsqrExceptionHandler> logger) : IExceptionHandler
{
    private const string ProblemJson = "application/problem+json";

    private readonly TsqrExceptionHandler _inner = new(logger);

    public ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        httpContext.Response.OnStarting(() =>
        {
            httpContext.Response.ContentType = ProblemJson;
            return Task.CompletedTask;
        });

        return _inner.TryHandleAsync(httpContext, exception, cancellationToken);
    }
}
