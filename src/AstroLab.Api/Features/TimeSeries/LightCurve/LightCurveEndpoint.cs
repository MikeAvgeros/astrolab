using AstroLab.Api.Features.Registration;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.TimeSeries.LightCurve;

/// <summary>Extracts a light curve (flux vs. time) from a staged time-series FITS table.</summary>
internal sealed class LightCurveEndpoint : IApiEndpoint<MapTimeSeriesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/light-curve", GetLightCurveAsync)
            .WithName("GetLightCurve")
            .WithSummary("Extracts a light curve (flux vs. time) from a staged time-series FITS table.")
            .Produces<LightCurveResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetLightCurveAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var lightCurveResult = await datasetReader.LoadLightCurveAsync(fileId, cancellationToken);

        return lightCurveResult.ToApiResult(data => TypedResults.Ok(
            LightCurveResponse.Create(fileId, [.. data.Time], [.. data.Flux])));
    }
}
