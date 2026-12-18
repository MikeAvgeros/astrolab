using System.Collections.Immutable;
using AstroLab.Api.Features.Registration;
using AstroLab.Core.Imaging;
using AstroLab.Core.Photometry;
using AstroLab.Core.Sources;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Images.MultiPhotometry;

/// <summary>Aperture photometry with instrumental magnitudes and uncertainties, run over every source detected in a staged image.</summary>
internal sealed class MultiPhotometryEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/photometry/sources", MeasureAllSourcesAsync)
            .WithName("MeasureImageSourcesPhotometry")
            .WithSummary("Measures aperture flux, instrumental magnitude, and uncertainty for every detected source in a staged image.")
            .Produces<MultiAperturePhotometryResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> MeasureAllSourcesAsync(
        string fileId,
        FitsDatasetReader datasetReader,
        CancellationToken cancellationToken,
        double thresholdSigma = SourceDetector.DefaultThresholdSigma,
        int minimumArea = SourceDetector.DefaultMinimumArea,
        int maxSources = SourceDetector.DefaultMaxSources,
        double apertureRadius = MultiAperturePhotometryRequest.DefaultApertureRadius,
        double annulusInnerRadius = MultiAperturePhotometryRequest.DefaultAnnulusInnerRadius,
        double annulusOuterRadius = MultiAperturePhotometryRequest.DefaultAnnulusOuterRadius,
        double magnitudeZeroPoint = MultiAperturePhotometryRequest.DefaultMagnitudeZeroPoint)
    {
        var request = MultiAperturePhotometryRequest.Create(
            thresholdSigma, minimumArea, maxSources, apertureRadius, annulusInnerRadius, annulusOuterRadius, magnitudeZeroPoint);

        var datasetResult = await datasetReader.LoadImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var (width, height) = dataset.Image.Resolve2DDimensions();

        var detectionResult = SourceDetector.Detect(
            dataset.Pixels, width, height, request.ThresholdSigma, request.MinimumArea, request.MaxSources);

        if (detectionResult.IsFailure)
        {
            return detectionResult.Error.ToProblem();
        }

        var statsResult = ImageStatistics.Compute(dataset.Pixels);

        if (statsResult.IsFailure)
        {
            return statsResult.Error.ToProblem();
        }

        var skySigma = ImageStatistics.ComputeSkyBackground(dataset.Pixels, statsResult.Value).SkySigma;

        var gain = PhotometricUncertainty.ReadDetectorGain(dataset.Hdu.Header);

        var sourceDtos = ImmutableList.CreateBuilder<SourcePhotometryDto>();

        foreach (var source in detectionResult.Value)
        {
            var measurementResult = ApertureEngine.MeasureNetFlux(
                dataset.Pixels, width, height, source.PixelX, source.PixelY,
                request.ApertureRadius, request.AnnulusInnerRadius, request.AnnulusOuterRadius);

            if (measurementResult.IsFailure)
            {
                continue;
            }

            var measurement = measurementResult.Value;

            var uncertaintyResult = PhotometricUncertainty.EstimateFluxUncertainty(measurement, skySigma, gain);

            if (uncertaintyResult.IsFailure)
            {
                continue;
            }

            var fluxUncertainty = uncertaintyResult.Value;

            var magnitudeResult = InstrumentalPhotometry.ComputeMagnitude(measurement.NetFlux, fluxUncertainty, request.MagnitudeZeroPoint);

            if (magnitudeResult.IsFailure)
            {
                continue;
            }

            var snrResult = PhotometricUncertainty.ComputeSignalToNoiseRatio(measurement.NetFlux, fluxUncertainty);

            sourceDtos.Add(SourcePhotometryDto.Create(
                source.Id, measurement.NetFlux, fluxUncertainty, magnitudeResult.Value.Magnitude, magnitudeResult.Value.MagnitudeUncertainty,
                snrResult.IsSuccess ? snrResult.Value : null));
        }

        return TypedResults.Ok(MultiAperturePhotometryResponse.Create(fileId, sourceDtos.ToImmutable()));
    }
}
