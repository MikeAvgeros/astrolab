using AstroLab.Core.Photometry;

namespace AstroLab.Api.Features.Images.Photometry;

internal sealed record AperturePhotometryRequest
{
    public required double CenterX { get; init; }

    public required double CenterY { get; init; }

    public required double ApertureRadius { get; init; }

    public required double AnnulusInnerRadius { get; init; }

    public required double AnnulusOuterRadius { get; init; }

    public BackgroundEstimationMethod BackgroundMethod { get; init; } = BackgroundEstimationMethod.Median;

    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ApertureRadius);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(AnnulusInnerRadius);

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(AnnulusOuterRadius);
    }
}
