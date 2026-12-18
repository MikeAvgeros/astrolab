using AstroLab.Core.Fits;
using AstroLab.Core.Imaging;
using AstroLab.Core.Result;

namespace AstroLab.Core.Photometry;

/// <summary>
/// Background-subtracted aperture photometry with its propagated uncertainty: the net flux, the sky
/// noise measured over the whole frame, the detector gain from the header when present, and the
/// resulting flux uncertainty and signal-to-noise ratio.
/// </summary>
public static class AperturePhotometer
{
    public static Result<AperturePhotometryMeasurement> Measure(
        ReadOnlySpan<float> pixels,
        int width,
        int height,
        FitsHeader header,
        double centerX,
        double centerY,
        double apertureRadius,
        double annulusInnerRadius,
        double annulusOuterRadius,
        BackgroundEstimationMethod backgroundMethod)
    {
        var measurementResult = ApertureEngine.MeasureNetFlux(
            pixels, width, height, centerX, centerY, apertureRadius, annulusInnerRadius, annulusOuterRadius, backgroundMethod);

        if (measurementResult.IsFailure)
        {
            return Result<AperturePhotometryMeasurement>.Failure(measurementResult.Error);
        }

        var measurement = measurementResult.Value;

        var statsResult = ImageStatistics.Compute(pixels);

        if (statsResult.IsFailure)
        {
            return Result<AperturePhotometryMeasurement>.Failure(statsResult.Error);
        }

        var skySigma = ImageStatistics.ComputeSkyBackground(pixels, statsResult.Value).SkySigma;

        var uncertaintyResult = PhotometricUncertainty.EstimateFluxUncertainty(
            measurement, skySigma, PhotometricUncertainty.ReadDetectorGain(header));

        if (uncertaintyResult.IsFailure)
        {
            return Result<AperturePhotometryMeasurement>.Failure(uncertaintyResult.Error);
        }

        var fluxUncertainty = uncertaintyResult.Value;

        // A zero uncertainty (a perfectly flat frame) has no defined SNR; the ratio is omitted, not an error.
        var snrResult = PhotometricUncertainty.ComputeSignalToNoiseRatio(measurement.NetFlux, fluxUncertainty);

        return new AperturePhotometryMeasurement
        {
            RawFlux = measurement.RawFlux,
            ApertureArea = measurement.ApertureArea,
            BackgroundPerPixel = measurement.BackgroundPerPixel,
            NetFlux = measurement.NetFlux,
            FluxUncertainty = fluxUncertainty,
            SignalToNoiseRatio = snrResult.IsSuccess ? snrResult.Value : null
        };
    }
}
