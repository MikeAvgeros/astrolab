using System.Text.Json.Serialization;

namespace AstroLab.Api.Features.Spectroscopy.ContinuumSubtract;

internal sealed record WavelengthRangeDto
{
    [JsonConstructor]
    private WavelengthRangeDto(double minWavelength, double maxWavelength)
    {
        MinWavelength = minWavelength;
        MaxWavelength = maxWavelength;
    }

    public double MinWavelength { get; }

    public double MaxWavelength { get; }

    public static WavelengthRangeDto Create(double minWavelength, double maxWavelength) =>
        new(minWavelength, maxWavelength);
}
