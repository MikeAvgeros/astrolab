namespace AstroLab.Core.Photometry;

public sealed record AperturePhotometryMeasurement
{
    public required double RawFlux { get; init; }

    public required double ApertureArea { get; init; }

    public required double BackgroundPerPixel { get; init; }

    public required double NetFlux { get; init; }

    public required double FluxUncertainty { get; init; }

    public double? SignalToNoiseRatio { get; init; }
}
