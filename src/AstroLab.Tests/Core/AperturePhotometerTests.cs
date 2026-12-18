using AstroLab.Core.Fits;
using AstroLab.Core.Photometry;
using AstroLab.Core.Result;

namespace AstroLab.Tests.Core;

public class AperturePhotometerTests
{
    private const int Size = 21;

    private static readonly FitsHeader EmptyHeader =
        FitsHeader.Parse(System.Text.Encoding.ASCII.GetBytes("END".PadRight(80))).Value;

    [Fact]
    public void Measure_OnNoisyBackground_ReportsNetFluxUncertaintyAndSnr()
    {
        var result = Measure(NoisyBackgroundWithStar(), apertureRadius: 3.0);

        Assert.True(result.IsSuccess);

        var measurement = result.Value;

        Assert.InRange(measurement.NetFlux, 90.0, 110.0);

        Assert.True(measurement.FluxUncertainty > 0.0);

        Assert.NotNull(measurement.SignalToNoiseRatio);

        Assert.Equal(measurement.NetFlux / measurement.FluxUncertainty, measurement.SignalToNoiseRatio.Value, precision: 9);
    }

    [Fact]
    public void Measure_OnPerfectlyFlatBackground_OmitsTheSnrInsteadOfFailing()
    {
        var pixels = new float[Size * Size];

        Array.Fill(pixels, 10f);

        pixels[(Size / 2) * Size + Size / 2] += 100f;

        var result = Measure(pixels, apertureRadius: 3.0);

        Assert.True(result.IsSuccess);

        Assert.Equal(0.0, result.Value.FluxUncertainty);

        Assert.Null(result.Value.SignalToNoiseRatio);
    }

    [Fact]
    public void Measure_WithAGainKeyword_IncludesSourceShotNoise()
    {
        var gainHeader = FitsHeader.Parse(
            System.Text.Encoding.ASCII.GetBytes("GAIN    =                  2.0".PadRight(80) + "END".PadRight(80))).Value;

        var pixels = NoisyBackgroundWithStar();

        var withoutGain = Measure(pixels, apertureRadius: 3.0).Value;

        var withGain = AperturePhotometer.Measure(
            pixels, Size, Size, gainHeader, 10.5, 10.5, 3.0, 6.0, 9.0, BackgroundEstimationMethod.Median).Value;

        Assert.True(withGain.FluxUncertainty > withoutGain.FluxUncertainty);
    }

    [Fact]
    public void Measure_WithANonPositiveApertureRadius_ReturnsTheValidationFailure()
    {
        var result = Measure(NoisyBackgroundWithStar(), apertureRadius: 0.0);

        Assert.True(result.IsFailure);
    }

    private static Result<AperturePhotometryMeasurement> Measure(float[] pixels, double apertureRadius) =>
        AperturePhotometer.Measure(
            pixels, Size, Size, EmptyHeader, 10.5, 10.5, apertureRadius, 6.0, 9.0, BackgroundEstimationMethod.Median);

    private static float[] NoisyBackgroundWithStar()
    {
        var pixels = new float[Size * Size];

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                pixels[y * Size + x] = 10f + (x + y) % 3;
            }
        }

        pixels[(Size / 2) * Size + Size / 2] += 100f;

        return pixels;
    }
}
