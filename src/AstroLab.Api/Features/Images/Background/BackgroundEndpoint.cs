using AstroLab.Api.Features.Registration;
using AstroLab.Core.Imaging;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.Images.Background;

/// <summary>Models the 2D sky background of a staged image on a mesh, reporting a robust background level and noise floor for source detection.</summary>
internal sealed class BackgroundEndpoint : IApiEndpoint<MapImagesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/background", ModelBackgroundAsync)
            .WithName("ModelImageBackground")
            .WithSummary("Models the 2D sky background of a staged image on a mesh.")
            .Produces<BackgroundModelResponse>()
            .ProducesApiProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> ModelBackgroundAsync(
        string fileId,
        FitsDatasetReader datasetReader,
        CancellationToken cancellationToken,
        int meshSizePixels = BackgroundModelRequest.DefaultMeshSizePixels)
    {
        var request = BackgroundModelRequest.Create(meshSizePixels);

        var datasetResult = await datasetReader.LoadImageAsync(fileId, cancellationToken);

        if (datasetResult.IsFailure)
        {
            return datasetResult.Error.ToProblem();
        }

        using var dataset = datasetResult.Value;

        var (width, height) = dataset.Image.Resolve2DDimensions();

        var modelResult = ImageBackgroundModeller.Model(dataset.Pixels, width, height, request.MeshSizePixels);

        return modelResult.ToApiResult(model =>
            TypedResults.Ok(BackgroundModelResponse.Create(fileId, model.MeshSizePixels, model.MedianBackground, model.BackgroundRms)));
    }
}
