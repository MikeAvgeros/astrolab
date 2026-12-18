using System.Collections.Immutable;
using AstroLab.Api.Features.Registration;
using AstroLab.Core.Spectroscopy;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Spectroscopy.Extract;

/// <summary>Extracts a 1D flux spectrum (optionally wavelength-calibrated) from the first image-bearing HDU classified as a spectrum.</summary>
internal sealed class ExtractEndpoint : IApiEndpoint<MapSpectroscopyEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/{fileId}/extract", ExtractAsync)
            .WithName("ExtractSpectrum")
            .WithSummary("Extracts a 1D flux spectrum (optionally wavelength-calibrated) from the first image-bearing HDU classified as a spectrum.")
            .Produces<SpectrumExtractionResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> ExtractAsync(
        string fileId,
        SpectrumExtractionRequest request,
        FitsDatasetReader datasetReader,
        CancellationToken cancellationToken)
    {
        request.Validate();

        var datasetResult = await datasetReader.LoadSpectrumImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var (width, height) = dataset.Image.Resolve2DDimensions();

        var dispersionBins = request.Axis == DispersionAxis.Horizontal ? width : height;

        var spectrum = new double[dispersionBins];

        var traceCenters = request.TraceCenters.ToArray();

        var extractResult = SpectrumExtractor.ExtractBoxcar(
            dataset.Pixels, width, height, request.Axis, traceCenters, request.ApertureHalfWidth, spectrum);

        if (extractResult.IsFailure)
        {
            return extractResult.Error.ToProblem();
        }

        ImmutableList<double>? wavelengths = null;

        if (request.DispersionCoefficients is { Count: > 0 } dispersionCoefficients)
        {
            var wavelengthBuffer = new double[dispersionBins];

            var pixelIndices = new double[dispersionBins];

            for (var i = 0; i < dispersionBins; i++)
            {
                pixelIndices[i] = i;
            }

            var wavelengthResult = SpectrumExtractor.ComputeWavelengths(pixelIndices, [.. dispersionCoefficients], wavelengthBuffer);

            if (wavelengthResult.IsFailure)
            {
                return wavelengthResult.Error.ToProblem();
            }

            wavelengths = [.. wavelengthBuffer];
        }

        return TypedResults.Ok(SpectrumExtractionResponse.Create(fileId, wavelengths, [.. spectrum]));
    }
}
