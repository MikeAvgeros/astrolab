using AstroLab.Api.Features.Registration;
using AstroLab.Api.Features.Spectroscopy;
using AstroLab.Core.Spectroscopy;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Measurements.SpectralClassification;

/// <summary>
/// Estimates a coarse spectral classification (OBAFGKM) from the absorption/emission-line density
/// of a 1D spectrum collapsed from the full spatial extent of a staged spectroscopic frame (no
/// trace/aperture is requested here, unlike <c>Extract</c>). The response is always a model-derived
/// estimate, never a precise spectral subtype.
/// </summary>
internal sealed class SpectralClassificationEndpoint : IApiEndpoint<MapMeasurementsEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/spectral-classification", ClassifySpectrumAsync)
            .WithName("ClassifySpectrum")
            .WithSummary("Estimates a coarse spectral classification from a staged spectrum's absorption/emission line density.")
            .Produces<SpectralClassificationResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> ClassifySpectrumAsync(
        string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken, double? significanceThreshold = null)
    {
        var request = SpectralClassificationRequest.Create(significanceThreshold);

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

        var classifyResult = SpectralTypeClassifier.Classify(
            extractResult.Value, request.SignificanceThreshold ?? SpectralLineDetector.DefaultSignificanceSigma);

        return classifyResult.ToApiResult(estimate =>
            TypedResults.Ok(SpectralClassificationResponse.Create(fileId, estimate.SpectralType, estimate.Confidence, SpectralTypeClassifier.MethodName)));
    }
}
