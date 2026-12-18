using AstroLab.Api.Features.Registration;
using AstroLab.Core.Imaging;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Fits.Quality;

/// <summary>Reports cross-cutting data-quality statistics (invalid pixel counts, saturation, dynamic range, usable-pixel fraction) for a staged FITS dataset's image data.</summary>
internal sealed class QualityEndpoint : IApiEndpoint<MapFitsEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/quality", GetQualityAsync)
            .WithName("GetFitsQuality")
            .WithSummary("Reports data-quality statistics for a staged FITS dataset's image data, distinguishing not-present, not-measurable, and measured-as-zero.")
            .Produces<FitsQualityResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetQualityAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var datasetResult = await datasetReader.LoadImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var reportResult = ImageQualityAnalyzer.Analyze(dataset.Pixels, dataset.Hdu.Header, dataset.Image);

        return reportResult.ToApiResult(report => TypedResults.Ok(FitsQualityResponse.Create(fileId, report)));
    }
}
