using AstroLab.Api.Features.Registration;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Images.ApertureCorrection;

/// <summary>Applies a multiplicative aperture correction to a measured flux, propagating uncertainty where supplied.</summary>
internal sealed class ApertureCorrectionEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/{fileId}/photometry/aperture-correction", ApplyApertureCorrectionAsync)
            .WithName("ApplyImageApertureCorrection")
            .WithSummary("Applies an aperture correction to a measured flux and propagates uncertainty where available.")
            .Produces<ApertureCorrectionResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> ApplyApertureCorrectionAsync(
        string fileId, ApertureCorrectionRequest request, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        request.Validate();

        var hduResult = await datasetReader.LoadImageMetadataAsync(fileId, cancellationToken);

        if (hduResult.IsFailure)
        {
            return hduResult.Error.ToProblem();
        }

        var correctionResult = Core.Photometry.ApertureCorrection.Apply(
            request.MeasuredFlux, request.CorrectionFactor, request.MeasuredFluxUncertainty);

        return correctionResult.ToApiResult(correction => TypedResults.Ok(
            ApertureCorrectionResponse.Create(fileId, correction.CorrectedFlux, correction.CorrectedFluxUncertainty)));
    }
}
