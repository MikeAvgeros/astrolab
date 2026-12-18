using AstroLab.Api.Features.Registration;
using AstroLab.Core.Spectroscopy;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Spectroscopy.EquivalentWidth;

/// <summary>Calculates the equivalent width of a spectral feature over a supplied wavelength interval.</summary>
internal sealed class EquivalentWidthEndpoint : IApiEndpoint<MapSpectroscopyEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/{fileId}/equivalent-width", CalculateEquivalentWidthAsync)
            .WithName("CalculateSpectrumEquivalentWidth")
            .WithSummary("Calculates the equivalent width (absorption or emission, per the documented sign convention) over a wavelength interval.")
            .Produces<EquivalentWidthResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> CalculateEquivalentWidthAsync(
        string fileId, EquivalentWidthRequest request, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        request.Validate();

        var datasetResult = await datasetReader.LoadSpectrumImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var spectrumResult = SpectrumFrameExtraction.ExtractFullFrame(dataset);

        if (spectrumResult.IsFailure)
        {
            return spectrumResult.Error.ToProblem();
        }

        var spectrum = spectrumResult.Value;

        var wavelengthsResult = SpectrumFrameExtraction.ResolveWavelengths(
            dataset.Hdu.Header, spectrum.Length, "spectroscopy.equivalent_width.no_wavelength_solution");

        if (wavelengthsResult.IsFailure)
        {
            return wavelengthsResult.Error.ToProblem();
        }

        var wavelengths = wavelengthsResult.Value;

        var windowWavelengths = new List<double>();

        var windowFlux = new List<double>();

        for (var i = 0; i < wavelengths.Length; i++)
        {
            if (wavelengths[i] >= request.MinWavelength && wavelengths[i] <= request.MaxWavelength)
            {
                windowWavelengths.Add(wavelengths[i]);

                windowFlux.Add(spectrum[i]);
            }
        }

        var equivalentWidthResult = EquivalentWidthCalculator.Calculate([.. windowWavelengths], [.. windowFlux]);

        return equivalentWidthResult.ToApiResult(equivalentWidth => TypedResults.Ok(EquivalentWidthResponse.Create(
            fileId, equivalentWidth, request.MinWavelength, request.MaxWavelength, isWavelengthCalibrated: true)));
    }
}
