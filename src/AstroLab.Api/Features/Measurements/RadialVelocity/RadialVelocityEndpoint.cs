using AstroLab.Api.Features.Registration;
using AstroLab.Core.Spectroscopy;

namespace AstroLab.Api.Features.Measurements.RadialVelocity;

/// <summary>
/// Measures radial velocity from the classical (non-relativistic) Doppler shift between a spectral
/// line's rest wavelength and its observed wavelength, as identified in file <c>fileId</c>'s staged
/// spectrum by the caller. Wavelengths are in nanometres, unlike the spectroscopy endpoints, which use
/// the file's native dispersion unit (typically Ångström).
/// </summary>
internal sealed class RadialVelocityEndpoint : IApiEndpoint<MapMeasurementsEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/radial-velocity", MeasureRadialVelocity)
            .WithName("MeasureRadialVelocity")
            .WithSummary("Measures radial velocity from a spectral line's Doppler shift.")
            .Produces<RadialVelocityResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest);
    }

    private static IResult MeasureRadialVelocity(string fileId, double restWavelengthNm, double observedWavelengthNm)
    {
        var request = RadialVelocityRequest.Create(restWavelengthNm, observedWavelengthNm);

        var velocityResult = RadialVelocityEstimator.EstimateKilometersPerSecond(request.ObservedWavelengthNm, request.RestWavelengthNm);

        return velocityResult.ToApiResult(radialVelocityKmPerSec =>
            TypedResults.Ok(RadialVelocityResponse.Create(fileId, radialVelocityKmPerSec, RadialVelocityEstimator.MethodName)));
    }
}
