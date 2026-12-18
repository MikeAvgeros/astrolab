using System.Collections.Immutable;
using AstroLab.Api.Configuration;
using AstroLab.Api.Features.Registration;
using AstroLab.Core.Imaging;
using AstroLab.Core.Result;
using AstroLab.Infrastructure.Storage;
using Microsoft.Extensions.Options;

namespace AstroLab.Api.Features.Images.Stack;

/// <summary>
/// Combines multiple staged images of the same field into a single stacked image via mean,
/// median, sum, or sigma-clipped combination, staging the composite as a new derived file.
/// </summary>
internal sealed class StackEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/stack", StackImagesAsync)
            .WithName("StackImages")
            .WithSummary("Combines multiple staged images into a single stacked image.")
            .Produces<ImageStackResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> StackImagesAsync(
        ImageStackRequest request,
        FitsDatasetReader datasetReader,
        ILocalFileStore fileStore,
        IOptions<StackingConfiguration> stackingOptions,
        CancellationToken cancellationToken)
    {
        request.Validate();

        var framesResult = await LoadFramesAsync(request.FileIds, datasetReader, stackingOptions.Value.MaxSamples, cancellationToken);

        if (framesResult.IsFailure)
        {
            return framesResult.Error.ToProblem();
        }

        var (frames, width, height) = framesResult.Value;

        var combineResult = ImageStacker.Combine(frames, width, height, request.Method);

        if (combineResult.IsFailure)
        {
            return combineResult.Error.ToProblem();
        }

        var resultFileId = fileStore.CreateStagingKey("fits");

        var writeResult = await FitsImageWriter.StageFloatImageAsync(
            fileStore, resultFileId, combineResult.Value, width, height, cancellationToken);

        return writeResult.ToApiResult(_ => TypedResults.Ok(ImageStackResponse.Create(request.FileIds, request.Method, resultFileId)));
    }

    private static async Task<Result<(List<ReadOnlyMemory<float>> Frames, int Width, int Height)>> LoadFramesAsync(
        ImmutableList<string> fileIds, FitsDatasetReader datasetReader, long maxSamples, CancellationToken cancellationToken)
    {
        var frames = new List<ReadOnlyMemory<float>>(fileIds.Count);

        var width = 0;

        var height = 0;

        var isFirstFrame = true;

        foreach (var fileId in fileIds)
        {
            var datasetResult = await datasetReader.LoadImageAsync(fileId, cancellationToken);

            if (datasetResult.IsFailure)
            {
                return Result<(List<ReadOnlyMemory<float>>, int, int)>.Failure(datasetResult.Error);
            }

            using var dataset = datasetResult.Value;

            var (frameWidth, frameHeight) = dataset.Image.Resolve2DDimensions();

            if (isFirstFrame)
            {
                width = frameWidth;

                height = frameHeight;

                isFirstFrame = false;

                if ((long)width * height * fileIds.Count > maxSamples)
                {
                    return Error.Validation(
                        "images.stack.too_large",
                        $"Stacking {fileIds.Count} frames of {width}x{height} exceeds the {maxSamples:N0}-sample limit for a single stack request.");
                }
            }
            else if (frameWidth != width || frameHeight != height)
            {
                return Error.Validation(
                    "images.stack.dimension_mismatch",
                    $"All staged images must share the same dimensions to be stacked; expected {width}x{height} but another image is {frameWidth}x{frameHeight}.");
            }

            frames.Add(dataset.Pixels.ToArray());
        }

        return (frames, width, height);
    }
}
