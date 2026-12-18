using AstroLab.Api.Features.Registration;
using AstroLab.Core.Sources;
using AstroLab.Infrastructure.ImageRendering;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Images.Overlay;

/// <summary>Renders a staged image to PNG with detected sources overlaid as markers.</summary>
internal sealed class OverlayEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/render/overlay", RenderOverlayAsync)
            .WithName("RenderImageSourceOverlay")
            .WithSummary("Renders a staged image to PNG with detected sources overlaid.")
            .Produces<Stream>(StatusCodes.Status200OK, "image/png")
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> RenderOverlayAsync(
        string fileId,
        FitsDatasetReader datasetReader,
        CancellationToken cancellationToken,
        double thresholdSigma = SourceDetector.DefaultThresholdSigma,
        int minimumArea = SourceDetector.DefaultMinimumArea,
        int maxSources = SourceDetector.DefaultMaxSources)
    {
        var request = OverlayRenderRequest.Create(thresholdSigma, minimumArea, maxSources);

        var datasetResult = await datasetReader.LoadImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var (width, height) = dataset.Image.Resolve2DDimensions();

        var detectionResult = SourceDetector.Detect(dataset.Pixels, width, height, request.ThresholdSigma, request.MinimumArea, request.MaxSources);

        if (detectionResult.IsFailure)
        {
            return detectionResult.Error.ToProblem();
        }

        var renderOptions = RenderOptions.Create();

        var renderResult = FitsImageRenderer.Render(dataset.Pixels, width, height, renderOptions);

        return renderResult.ToApiResult(rendered =>
        {
            var overlaid = OverlayRenderer.DrawSourceMarkers(rendered, detectionResult.Value, width, height);

            return TypedResults.File(PngRenderer.Encode(overlaid), "image/png");
        });
    }
}
