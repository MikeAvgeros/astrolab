using System.Collections.Immutable;
using AstroLab.Api.Features.Registration;
using AstroLab.Core.Result;
using AstroLab.Core.Spectroscopy;

namespace AstroLab.Api.Features.Spectroscopy.Redshift;

/// <summary>
/// Estimates redshift either from paired observed-vs-rest spectral line wavelengths, or (when a
/// full observed spectrum and rest-frame template are supplied) by cross-correlating the template
/// against the observed spectrum over a trial redshift range. All wavelengths share the file's native
/// dispersion unit (typically Ångström), not nanometres.
/// </summary>
internal sealed class RedshiftEndpoint : IApiEndpoint<MapSpectroscopyEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/{fileId}/redshift", EstimateRedshift)
            .WithName("EstimateRedshift")
            .WithSummary(
                "Estimates redshift from observed-vs-rest line wavelengths, or by cross-correlating an observed spectrum against a rest-frame template.")
            .Produces<RedshiftEstimationResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest);
    }

    private static IResult EstimateRedshift(string fileId, RedshiftEstimationRequest request)
    {
        if (request is
            {
                ObservedSpectrumWavelengths: { Count: > 0 } observedSpectrumWavelengths,
                ObservedFlux: { Count: > 0 } observedFlux,
                TemplateWavelengths: { Count: > 0 } templateWavelengths,
                TemplateFlux: { Count: > 0 } templateFlux
            })
        {
            return EstimateByCrossCorrelation(
                fileId, request, observedSpectrumWavelengths, observedFlux, templateWavelengths, templateFlux);
        }

        if (request.ObservedWavelengths is null || request.RestWavelengths is null)
        {
            return Error.Validation(
                "spectroscopy.redshift.missing_inputs",
                "Either ObservedWavelengths/RestWavelengths, or ObservedSpectrumWavelengths/ObservedFlux/TemplateWavelengths/TemplateFlux, must be supplied.")
                .ToProblem();
        }

        var estimateResult = RedshiftEstimator.Estimate([.. request.ObservedWavelengths], [.. request.RestWavelengths]);

        return estimateResult.ToApiResult(estimate =>
            TypedResults.Ok(RedshiftEstimationResponse.Create(fileId, estimate.Redshift, estimate.Uncertainty, "line_pairs")));
    }

    private static IResult EstimateByCrossCorrelation(
        string fileId,
        RedshiftEstimationRequest request,
        ImmutableList<double> observedSpectrumWavelengths,
        ImmutableList<double> observedFlux,
        ImmutableList<double> templateWavelengths,
        ImmutableList<double> templateFlux)
    {
        if (request.MinRedshift is not { } minRedshift || request.MaxRedshift is not { } maxRedshift)
        {
            return Error.Validation(
                "spectroscopy.redshift.missing_range", "MinRedshift and MaxRedshift are required for the cross-correlation method.")
                .ToProblem();
        }

        var correlateResult = SpectrumCrossCorrelator.CorrelateAgainstTemplate(
            [.. observedSpectrumWavelengths],
            [.. observedFlux],
            [.. templateWavelengths],
            [.. templateFlux],
            minRedshift,
            maxRedshift);

        return correlateResult.ToApiResult(correlate =>
            TypedResults.Ok(RedshiftEstimationResponse.Create(fileId, correlate.Redshift, correlate.RedshiftUncertainty, "cross_correlation")));
    }
}
