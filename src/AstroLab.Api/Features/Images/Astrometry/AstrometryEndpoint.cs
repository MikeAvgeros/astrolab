using System.Collections.Immutable;
using AstroLab.Api.Features.Registration;
using AstroLab.Core.Astrometry;
using AstroLab.Core.Result;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Images.Astrometry;

/// <summary>Converts between pixel and celestial (RA/Dec) coordinates via a staged image's FITS WCS, and reports the WCS solution, pixel scale, orientation, and validation diagnostics.</summary>
internal sealed class AstrometryEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/astrometry/wcs", GetWcsAsync)
            .WithName("GetWcs")
            .WithSummary("Reports the WCS solution (coordinate system, projection, reference pixel/coordinates, pixel scale, rotation) for a staged image.")
            .Produces<WcsMetadataResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        app.MapGet("/{fileId}/astrometry/pixel-to-world", ConvertPixelToWorldAsync)
            .WithName("ConvertPixelToWorld")
            .WithSummary("Converts a pixel position to world (RA/Dec) coordinates via the image's WCS.")
            .Produces<WorldCoordinateResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        app.MapGet("/{fileId}/astrometry/world-to-pixel", ConvertWorldToPixelAsync)
            .WithName("ConvertWorldToPixel")
            .WithSummary("Converts world (RA/Dec) coordinates to a pixel position via the image's WCS.")
            .Produces<PixelCoordinateResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        app.MapGet("/{fileId}/astrometry/pixel-scale", GetPixelScaleAsync)
            .WithName("GetPixelScale")
            .WithSummary("Reports the angular pixel scale (arcsec/pixel and degrees/pixel, per axis) derived from the image's WCS.")
            .Produces<PixelScaleResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        app.MapGet("/{fileId}/astrometry/orientation", GetOrientationAsync)
            .WithName("GetOrientation")
            .WithSummary("Reports the image's position angle relative to celestial north, and whether it is mirrored, derived from the image's WCS.")
            .Produces<OrientationResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        app.MapPost("/{fileId}/astrometry/pixel-to-world", ConvertPixelToWorldBatchAsync)
            .WithName("ConvertPixelToWorldBatch")
            .WithSummary("Converts multiple pixel positions to world (RA/Dec) coordinates in one request.")
            .Produces<PixelToWorldBatchResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        app.MapPost("/{fileId}/astrometry/world-to-pixel", ConvertWorldToPixelBatchAsync)
            .WithName("ConvertWorldToPixelBatch")
            .WithSummary("Converts multiple world (RA/Dec) coordinates to pixel positions in one request.")
            .Produces<WorldToPixelBatchResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);

        app.MapGet("/{fileId}/astrometry/validate", ValidateWcsAsync)
            .WithName("ValidateWcs")
            .WithSummary("Validates the image's WCS solution: invertibility, axis orthogonality, pixel-scale symmetry, and pixel-to-world-to-pixel round-trip consistency.")
            .Produces<WcsValidationResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetWcsAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var wcsResult = await LoadWcsAsync(fileId, datasetReader, cancellationToken);

        return wcsResult.ToApiResult(wcs => TypedResults.Ok(WcsMetadataResponse.Create(fileId, wcs)));
    }

    private static async Task<IResult> ConvertPixelToWorldAsync(
        string fileId, double pixelX, double pixelY, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var request = PixelToWorldRequest.Create(pixelX, pixelY);

        var wcsResult = await LoadWcsAsync(fileId, datasetReader, cancellationToken);

        if (wcsResult.IsFailure)
        {
            return wcsResult.Error.ToProblem();
        }

        var worldResult = wcsResult.Value.PixelToWorld(request.PixelX, request.PixelY);

        return worldResult.ToApiResult(world => TypedResults.Ok(WorldCoordinateResponse.Create(fileId, world.RightAscension, world.Declination)));
    }

    private static async Task<IResult> ConvertWorldToPixelAsync(
        string fileId, double rightAscension, double declination, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var request = WorldToPixelRequest.Create(rightAscension, declination);

        var wcsResult = await LoadWcsAsync(fileId, datasetReader, cancellationToken);

        if (wcsResult.IsFailure)
        {
            return wcsResult.Error.ToProblem();
        }

        var pixelResult = wcsResult.Value.WorldToPixel(request.RightAscension, request.Declination);

        return pixelResult.ToApiResult(pixel => TypedResults.Ok(PixelCoordinateResponse.Create(fileId, pixel.PixelX, pixel.PixelY)));
    }

    private static async Task<IResult> GetPixelScaleAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var wcsResult = await LoadWcsAsync(fileId, datasetReader, cancellationToken);

        return wcsResult.ToApiResult(wcs => TypedResults.Ok(PixelScaleResponse.Create(fileId, wcs)));
    }

    private static async Task<IResult> GetOrientationAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var wcsResult = await LoadWcsAsync(fileId, datasetReader, cancellationToken);

        return wcsResult.ToApiResult(wcs => TypedResults.Ok(OrientationResponse.Create(fileId, wcs)));
    }

    private static async Task<IResult> ConvertPixelToWorldBatchAsync(
        string fileId, PixelToWorldBatchRequest request, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        request.Validate();

        var wcsResult = await LoadWcsAsync(fileId, datasetReader, cancellationToken);

        if (wcsResult.IsFailure)
        {
            return wcsResult.Error.ToProblem();
        }

        var wcs = wcsResult.Value;

        var pairs = ImmutableList.CreateBuilder<PixelWorldPairDto>();

        foreach (var point in request.Points)
        {
            var worldResult = wcs.PixelToWorld(point.PixelX, point.PixelY);

            if (worldResult.IsFailure)
            {
                return worldResult.Error.ToProblem();
            }

            pairs.Add(PixelWorldPairDto.Create(point.PixelX, point.PixelY, worldResult.Value.RightAscension, worldResult.Value.Declination));
        }

        return TypedResults.Ok(PixelToWorldBatchResponse.Create(fileId, pairs.ToImmutable()));
    }

    private static async Task<IResult> ConvertWorldToPixelBatchAsync(
        string fileId, WorldToPixelBatchRequest request, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        request.Validate();

        var wcsResult = await LoadWcsAsync(fileId, datasetReader, cancellationToken);

        if (wcsResult.IsFailure)
        {
            return wcsResult.Error.ToProblem();
        }

        var wcs = wcsResult.Value;

        var pairs = ImmutableList.CreateBuilder<WorldPixelPairDto>();

        foreach (var point in request.Points)
        {
            var pixelResult = wcs.WorldToPixel(point.RightAscension, point.Declination);

            if (pixelResult.IsFailure)
            {
                return pixelResult.Error.ToProblem();
            }

            pairs.Add(WorldPixelPairDto.Create(point.RightAscension, point.Declination, pixelResult.Value.PixelX, pixelResult.Value.PixelY));
        }

        return TypedResults.Ok(WorldToPixelBatchResponse.Create(fileId, pairs.ToImmutable()));
    }

    private static async Task<IResult> ValidateWcsAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var hduResult = await datasetReader.LoadImageMetadataAsync(fileId, cancellationToken);

        if (hduResult.IsFailure)
        {
            return hduResult.Error.ToProblem();
        }

        var hdu = hduResult.Value;

        var wcsResult = Wcs.FromHeader(hdu.Header);

        if (wcsResult.IsFailure)
        {
            return wcsResult.Error.ToProblem();
        }

        if (hdu.Image is not { } image)
        {
            return Error.Validation("fits.data.no_image", "The file does not contain an HDU with pixel data.").ToProblem();
        }

        var (width, height) = image.Resolve2DDimensions();

        var reportResult = WcsValidator.Validate(wcsResult.Value, width, height);

        return reportResult.ToApiResult(report => TypedResults.Ok(WcsValidationResponse.Create(fileId, report)));
    }

    private static async Task<Result<Wcs>> LoadWcsAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var hduResult = await datasetReader.LoadImageMetadataAsync(fileId, cancellationToken);

        if (hduResult.IsFailure)
        {
            return Result<Wcs>.Failure(hduResult.Error);
        }

        return Wcs.FromHeader(hduResult.Value.Header);
    }
}
