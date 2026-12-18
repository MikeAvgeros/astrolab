using AstroLab.Api.Features.Registration;
using AstroLab.Core.Spectroscopy;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Spectroscopy.Lines;

/// <summary>
/// Detects and characterises spectral lines in a 1D spectrum collapsed from the full spatial extent of a
/// staged frame. Without dispersion coefficients, positions and widths stay in dispersion-bin indices.
/// </summary>
internal sealed class LinesEndpoint : IApiEndpoint<MapSpectroscopyEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/lines", DetectLinesAsync)
            .WithName("DetectSpectralLines")
            .WithSummary("Detects and characterises absorption/emission spectral lines in an extracted 1D spectrum.")
            .Produces<LineDetectionResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> DetectLinesAsync(
        string fileId,
        FitsDatasetReader datasetReader,
        CancellationToken cancellationToken,
        double? significanceThreshold = null,
        double[]? dispersionCoefficients = null,
        int continuumWindowBins = SpectralLineDetector.DefaultContinuumWindowBins)
    {
        var request = LineDetectionRequest.Create(significanceThreshold, dispersionCoefficients, continuumWindowBins);

        var datasetResult = await datasetReader.LoadSpectrumImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var extractResult = SpectrumFrameExtraction.ExtractFullFrame(dataset);

        if (extractResult.IsFailure)
        {
            return extractResult.Error.ToProblem();
        }

        var detectResult = SpectralLineDetector.Detect(
            extractResult.Value, request.SignificanceThreshold ?? SpectralLineDetector.DefaultSignificanceSigma, request.ContinuumWindowBins);

        return detectResult.ToApiResult(lines => TypedResults.Ok(LineDetectionResponse.Create(
            fileId,
            [.. lines.Select(line => ToDto(line, request.DispersionCoefficients))])));
    }

    private static SpectralLineDto ToDto(DetectedSpectralLine line, double[]? dispersionCoefficients)
    {
        if (dispersionCoefficients is not { Length: > 0 })
        {
            return SpectralLineDto.Create(line.Position, line.Flux, line.Fwhm, line.Position, isWavelengthCalibrated: false);
        }

        var wavelength = SpectrumExtractor.EvaluateWavelength(line.Position, dispersionCoefficients);

        var leftWavelength = SpectrumExtractor.EvaluateWavelength(line.Position - line.Fwhm / 2.0, dispersionCoefficients);

        var rightWavelength = SpectrumExtractor.EvaluateWavelength(line.Position + line.Fwhm / 2.0, dispersionCoefficients);

        var fwhmWavelength = Math.Abs(rightWavelength - leftWavelength);

        return SpectralLineDto.Create(wavelength, line.Flux, fwhmWavelength, line.Position, isWavelengthCalibrated: true);
    }
}
