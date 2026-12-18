using AstroLab.Api.Features.Registration;
using AstroLab.Core.Astrometry;

namespace AstroLab.Api.Features.Measurements.PhysicalSize;

/// <summary>
/// Converts an angular size and a caller-supplied distance into a physical size, using the
/// small-angle relation that defines the parsec: physical size in AU equals angular size in
/// arcseconds times distance in parsecs. Distance is a caller-supplied assumption, so the result is
/// always distance-dependent rather than a direct measurement.
/// </summary>
internal sealed class PhysicalSizeEndpoint : IApiEndpoint<MapMeasurementsEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/physical-size", CalculatePhysicalSize)
            .WithName("CalculatePhysicalSize")
            .WithSummary("Converts an angular size and a known distance into a physical size.")
            .Produces<PhysicalSizeResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest);
    }

    private static IResult CalculatePhysicalSize(double angularSizeArcsec, double distanceParsecs)
    {
        var request = PhysicalSizeRequest.Create(angularSizeArcsec, distanceParsecs);

        var physicalSizeResult = PhysicalSizeCalculator.ComputeAstronomicalUnits(request.AngularSizeArcsec, request.DistanceParsecs);

        return physicalSizeResult.ToApiResult(physicalSizeAu =>
            TypedResults.Ok(PhysicalSizeResponse.Create(
                request.AngularSizeArcsec, request.DistanceParsecs, physicalSizeAu, PhysicalSizeCalculator.MethodName)));
    }
}
