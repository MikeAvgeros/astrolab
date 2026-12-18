using AstroLab.Core.Result;

namespace AstroLab.Api.Features;

internal static class ResultEndpointExtensions
{
    extension(Error error)
    {
        public IResult ToProblem() => error.Category switch
        {
            ErrorCategory.Validation => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status400BadRequest, title: error.Code),
            ErrorCategory.NotFound => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status404NotFound, title: error.Code),
            ErrorCategory.Conflict => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status409Conflict, title: error.Code),
            ErrorCategory.Unauthorized => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status401Unauthorized, title: error.Code),
            ErrorCategory.Cancelled => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status408RequestTimeout, title: error.Code),
            ErrorCategory.Infrastructure => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status502BadGateway, title: error.Code),
            ErrorCategory.NotImplemented => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status501NotImplemented, title: error.Code),
            _ => TypedResults.Problem(detail: error.Message, statusCode: StatusCodes.Status500InternalServerError, title: error.Code),
        };
    }

    extension<TValue>(Result<TValue> result)
    {
        public IResult ToApiResult(Func<TValue, IResult> onSuccess) =>
            result switch
            {
                { IsSuccess: true } => onSuccess(result.Value),
                { IsSuccess: false } => result.Error.ToProblem(),
            };
    }
}
