using System.Text.Json.Serialization;

namespace AstroLab.Api.Features.Images.Astrometry;

internal sealed record PixelPointDto
{
    [JsonConstructor]
    private PixelPointDto(double pixelX, double pixelY)
    {
        PixelX = pixelX;
        PixelY = pixelY;
    }

    public double PixelX { get; }

    public double PixelY { get; }

    public static PixelPointDto Create(double pixelX, double pixelY) =>
        new(pixelX, pixelY);
}
