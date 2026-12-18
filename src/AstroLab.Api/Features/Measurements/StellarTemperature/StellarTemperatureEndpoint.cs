using AstroLab.Api.Features.Registration;
using AstroLab.Core.Photometry;

namespace AstroLab.Api.Features.Measurements.StellarTemperature;

/// <summary>
/// Estimates a star's effective temperature from a colour index via the Ballesteros (2012)
/// colour-temperature relation. The response is always a model-derived estimate, never a direct
/// measurement.
/// </summary>
internal sealed class StellarTemperatureEndpoint : IApiEndpoint<MapMeasurementsEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/stellar-temperature", EstimateTemperature)
            .WithName("EstimateStellarTemperature")
            .WithSummary("Estimates a star's effective temperature from a colour index.")
            .Produces<StellarTemperatureResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest);
    }

    private static IResult EstimateTemperature(double colourIndex)
    {
        var request = StellarTemperatureRequest.Create(colourIndex);

        var estimateResult = StellarTemperatureEstimator.EstimateKelvin(request.ColourIndex);

        return estimateResult.ToApiResult(temperatureKelvin =>
            TypedResults.Ok(StellarTemperatureResponse.Create(request.ColourIndex, temperatureKelvin, StellarTemperatureEstimator.MethodName)));
    }
}
