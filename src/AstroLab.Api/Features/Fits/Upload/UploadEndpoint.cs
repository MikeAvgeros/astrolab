using AstroLab.Api.Features.Registration;
using AstroLab.Infrastructure.Storage;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace AstroLab.Api.Features.Fits.Upload;

/// <summary>
/// Streams a raw FITS file upload directly to local staging storage, then validates the staged
/// file's header structure and discards it if it is not a conforming FITS file.
/// </summary>
internal sealed class UploadEndpoint : IApiEndpoint<MapFitsEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/upload", UploadAsync)
            .WithName("UploadFits")
            .WithSummary("Streams a raw FITS file body to local staging storage, rejecting files that are not valid FITS.")
            .Accepts<Stream>("application/octet-stream")
            .Produces<FitsUploadResponse>(StatusCodes.Status201Created)
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status413PayloadTooLarge);
    }

    private static async Task<IResult> UploadAsync(
        HttpRequest request,
        ILocalFileStore fileStore,
        StagedFitsValidator stagedFitsValidator,
        IOptions<LocalFileStoreOptions> storageOptions,
        CancellationToken cancellationToken)
    {
        var maxRequestBodySizeFeature = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (maxRequestBodySizeFeature is { IsReadOnly: false })
        {
            maxRequestBodySizeFeature.MaxRequestBodySize = storageOptions.Value.MaxUploadSizeBytes;
        }

        var fileId = fileStore.CreateStagingKey("fits");

        var writeResult = await fileStore.WriteAsync(fileId, request.BodyReader, cancellationToken);

        if (writeResult.IsFailure)
        {
            return writeResult.Error.ToProblem();
        }

        var validationResult = await stagedFitsValidator.ValidateOrDiscardAsync(fileId, cancellationToken);

        if (validationResult.IsFailure)
        {
            return validationResult.Error.ToProblem();
        }

        return TypedResults.CreatedAtRoute(
            FitsUploadResponse.Create(fileId, writeResult.Value.SizeBytes), RouteNames.FitsHeader, new { fileId });
    }
}
