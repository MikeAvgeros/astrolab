using AstroLab.Api.Features.Registration;
using AstroLab.Core.TimeSeries;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.TimeSeries.Detrend;

/// <summary>Removes a long-term trend (linear or moving-median) from a staged light curve.</summary>
internal sealed class DetrendEndpoint : IApiEndpoint<MapTimeSeriesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/{fileId}/detrend", DetrendLightCurveAsync)
            .WithName("DetrendLightCurve")
            .WithSummary("Removes a long-term trend (linear or moving-median) from a staged light curve.")
            .Produces<DetrendResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> DetrendLightCurveAsync(
        string fileId, DetrendRequest request, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        request.Validate();

        var lightCurveResult = await datasetReader.LoadLightCurveAsync(fileId, cancellationToken);

        if (lightCurveResult.IsFailure)
        {
            return lightCurveResult.Error.ToProblem();
        }

        var data = lightCurveResult.Value;

        var detrendResult = LightCurveDetrender.Detrend(data.Time, data.Flux, request.Method, request.WindowDuration);

        return detrendResult.ToApiResult(detrended =>
            TypedResults.Ok(DetrendResponse.Create(fileId, [.. data.Time], [.. detrended])));
    }
}
