using AstroLab.Api.Features.Registration;
using AstroLab.Core.Photometry;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Images.Photometry;

/// <summary>Aperture photometry: background-subtracted flux measurement at a pixel position.</summary>
internal sealed class PhotometryEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/{fileId}/photometry/aperture", MeasureApertureAsync)
            .WithName("MeasureAperturePhotometry")
            .WithSummary("Measures background-subtracted aperture flux at a pixel position in the first image-bearing HDU.")
            .Produces<AperturePhotometryResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> MeasureApertureAsync(
        string fileId,
        AperturePhotometryRequest request,
        FitsDatasetReader datasetReader,
        CancellationToken cancellationToken)
    {
        request.Validate();

        var datasetResult = await datasetReader.LoadImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var (width, height) = dataset.Image.Resolve2DDimensions();

        var measurementResult = AperturePhotometer.Measure(
            dataset.Pixels,
            width,
            height,
            dataset.Hdu.Header,
            request.CenterX,
            request.CenterY,
            request.ApertureRadius,
            request.AnnulusInnerRadius,
            request.AnnulusOuterRadius,
            request.BackgroundMethod);

        return measurementResult.ToApiResult(measurement => TypedResults.Ok(AperturePhotometryResponse.Create(
            fileId,
            measurement.RawFlux,
            measurement.ApertureArea,
            measurement.BackgroundPerPixel,
            measurement.NetFlux,
            measurement.FluxUncertainty,
            measurement.SignalToNoiseRatio)));
    }
}
