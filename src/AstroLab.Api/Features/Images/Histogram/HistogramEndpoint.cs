using AstroLab.Api.Features.Registration;
using AstroLab.Core.Imaging;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Images.Histogram;

/// <summary>Computes a pixel-value histogram for the first image-bearing HDU of a staged FITS file, suitable for client-side rendering.</summary>
internal sealed class HistogramEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/histogram", GetHistogramAsync)
            .WithName("GetImageHistogram")
            .WithSummary("Computes a pixel-value histogram for the first image-bearing HDU.")
            .Produces<ImageHistogramResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetHistogramAsync(
        string fileId,
        FitsDatasetReader datasetReader,
        CancellationToken cancellationToken,
        int binCount = ImageStatistics.DefaultDisplayHistogramBinCount)
    {
        var request = HistogramRequest.Create(binCount);

        var datasetResult = await datasetReader.LoadImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var pixels = dataset.Pixels;

        var statsResult = ImageStatistics.Compute(pixels);

        if (statsResult.IsFailure)
        {
            return statsResult.Error.ToProblem();
        }

        var histogramResult = ImageStatistics.ComputeHistogram(pixels, statsResult.Value, request.BinCount);

        return histogramResult.ToApiResult(histogram => TypedResults.Ok(ImageHistogramResponse.Create(fileId, histogram)));
    }
}
