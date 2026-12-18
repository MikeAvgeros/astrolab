using AstroLab.Api.Features.Registration;
using AstroLab.Core.TimeSeries;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.TimeSeries.Transit;

/// <summary>
/// Searches a light curve for periodic transit (brightness-dip) signals using a Box Least Squares
/// search, characterising a detected candidate's period, depth, duration, and epoch.
/// </summary>
internal sealed class TransitEndpoint : IApiEndpoint<MapTimeSeriesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/transit", SearchForTransitsAsync)
            .WithName("SearchLightCurveTransits")
            .WithSummary("Searches a light curve for periodic transit (brightness-dip) signals using a Box Least Squares search.")
            .Produces<TransitResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> SearchForTransitsAsync(
        string fileId, double minPeriod, double maxPeriod, double minTransitDepth, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var request = TransitRequest.Create(minPeriod, maxPeriod, minTransitDepth);

        var lightCurveResult = await datasetReader.LoadLightCurveAsync(fileId, cancellationToken);

        if (lightCurveResult.IsFailure)
        {
            return lightCurveResult.Error.ToProblem();
        }

        var data = lightCurveResult.Value;

        var searchResult = TransitSearch.Search(data.Time, data.Flux, request.MinPeriod, request.MaxPeriod, request.MinTransitDepth);

        return searchResult.ToApiResult(search => TypedResults.Ok(
            TransitResponse.Create(fileId, search.Period, search.Depth, search.Duration, search.Epoch)));
    }
}
