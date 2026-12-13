namespace AstroLab.Api.Features;

public static class NotImplementedResult
{
    public static IResult Value(string code, string message) =>
        TypedResults.Problem(detail: message, statusCode: StatusCodes.Status501NotImplemented, title: code);
}
