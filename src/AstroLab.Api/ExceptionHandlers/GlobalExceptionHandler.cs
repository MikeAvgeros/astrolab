using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AstroLab.Api.ExceptionHandlers;

/// <summary>
/// Global exception handler: the safety net for anything not handled as a <c>Result&lt;T&gt;</c> or as a
/// request-boundary failure by <see cref="RequestValidationExceptionHandler"/>. Logs the exception
/// server-side and returns a generic RFC 7807 <c>application/problem+json</c> response with status 500.
/// <para>
/// The <c>traceId</c> extension carries the current OpenTelemetry trace id, which is what makes a
/// support ticket traceable to the exact request. The exception itself, its message and its stack
/// trace never reach the client.
/// </para>
/// </summary>
internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const string UnexpectedErrorCode = "unexpected_error";

    /// <summary>The RFC 7807 media type every error response is labelled with.</summary>
    private const string ProblemJsonMediaType = "application/problem+json";

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.TraceId.ToString() ?? httpContext.TraceIdentifier;

        LogException(httpContext, exception, traceId);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = UnexpectedErrorCode,
            Detail = "An unexpected error occurred while processing the request.",
            Instance = httpContext.Request.Path
        };

        if (!string.IsNullOrEmpty(traceId))
        {
            problemDetails.Extensions["traceId"] = traceId;
        }

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

        // The media type is stated explicitly because WriteAsJsonAsync defaults to application/json,
        // and UseStatusCodePages already labels its responses application/problem+json.
        await httpContext.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: ProblemJsonMediaType,
            cancellationToken);

        return true;
    }

    /// <summary>
    /// One line per failure: where it happened (endpoint, method, route template), what it was
    /// (exception type, status) and the trace id. The query string is never logged. An unexpected
    /// failure keeps its exception so the full stack trace is available server-side.
    /// </summary>
    private void LogException(HttpContext httpContext, Exception exception, string traceId)
    {
        // ExceptionHandlerMiddleware clears the routed endpoint before it runs this handler, so
        // the original is read from its feature.
        var endpoint = httpContext.Features.Get<IExceptionHandlerFeature>()?.Endpoint ?? httpContext.GetEndpoint();
        var operation = endpoint?.DisplayName ?? "unmatched";
        var route = endpoint is RouteEndpoint { RoutePattern.RawText: { } rawText } ? rawText : "unmatched";

        logger.LogError(
            exception,
            "Unhandled exception: {Operation} {Method} {Route} returned {StatusCode}. "
            + "ExceptionType: {ExceptionType}, TraceId: {TraceId}",
            operation,
            httpContext.Request.Method,
            route,
            StatusCodes.Status500InternalServerError,
            exception.GetType().Name,
            traceId);
    }
}
