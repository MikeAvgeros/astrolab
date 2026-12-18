using AstroLab.Api.Features.Registration;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Fits.Observation;

/// <summary>Reports observation metadata and provenance for a staged FITS file, keeping values read directly from the FITS header distinct from values AstroLab derives (such as WCS-based pixel scale).</summary>
internal sealed class ObservationEndpoint : IApiEndpoint<MapFitsEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/observation", GetObservationAsync)
            .WithName("GetFitsObservation")
            .WithSummary("Reports observation date/time, target, instrument, filter, exposure, detector, and calibration/provenance metadata, plus AstroLab-derived WCS/pixel-scale information.")
            .Produces<ObservationResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetObservationAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var hdusResult = await datasetReader.ReadAllHdusAsync(fileId, cancellationToken);

        return hdusResult.ToApiResult(hdus => TypedResults.Ok(ObservationResponse.Create(fileId, hdus)));
    }
}
