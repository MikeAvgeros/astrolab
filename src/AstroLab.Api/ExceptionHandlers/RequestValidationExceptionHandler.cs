using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;

namespace AstroLab.Api.ExceptionHandlers;

/// <summary>
/// Maps request-boundary failures to 400: an <see cref="ArgumentException"/> raised by binding or by the
/// request DTOs, and a <see cref="BadHttpRequestException"/> (which needs <c>ThrowOnBadRequest</c>, set in
/// <c>Program.cs</c>). An <see cref="ArgumentException"/> raised below the API layer is a bug, not a client
/// error, and is left to <see cref="GlobalExceptionHandler"/>.
/// <para>
/// The response text is fixed. An exception message can quote what the caller sent, so at most the
/// parameter name is returned.
/// </para>
/// </summary>
internal sealed class RequestValidationExceptionHandler : IExceptionHandler
{
    private const string InvalidRequestCode = "invalid_request";
    private const string InvalidRequestDetail = "The request is invalid.";
    private const string UnreadableRequestDetail = "The request could not be read.";
    private const string AstroLabAssemblyPrefix = "AstroLab.";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (detail, statusCode) = exception switch
        {
            ArgumentException { ParamName: { Length: > 0 } parameterName } argumentException when IsRequestBoundaryFailure(argumentException) =>
                ($"The value of '{parameterName}' is invalid.", StatusCodes.Status400BadRequest),
            ArgumentException argumentException when IsRequestBoundaryFailure(argumentException) =>
                (InvalidRequestDetail, StatusCodes.Status400BadRequest),
            BadHttpRequestException badHttpRequestException => (UnreadableRequestDetail, badHttpRequestException.StatusCode),
            _ => ((string?)null, 0)
        };

        if (detail is null)
        {
            return false;
        }

        await TypedResults.Problem(title: InvalidRequestCode, detail: detail, statusCode: statusCode)
            .ExecuteAsync(httpContext);

        return true;
    }

    private static bool IsRequestBoundaryFailure(ArgumentException exception)
    {
        foreach (var frame in new StackTrace(exception, fNeedFileInfo: false).GetFrames())
        {
            var declaringType = frame.GetMethod()?.DeclaringType;

            if (declaringType is null)
            {
                continue;
            }

            if (declaringType.Assembly == typeof(Utf8JsonWriter).Assembly)
            {
                return false;
            }

            if (declaringType.Assembly.GetName().Name?.StartsWith(AstroLabAssemblyPrefix, StringComparison.Ordinal) == true)
            {
                return declaringType.Assembly == typeof(RequestValidationExceptionHandler).Assembly;
            }
        }

        return true;
    }
}
