namespace AstroLab.Api.Features.Images.Background;

internal sealed record BackgroundModelRequest
{
    internal const int DefaultMeshSizePixels = 64;

    private BackgroundModelRequest(int meshSizePixels)
    {
        MeshSizePixels = meshSizePixels;
    }

    public int MeshSizePixels { get; }

    public static BackgroundModelRequest Create(int meshSizePixels)
    {
        var request = new BackgroundModelRequest(meshSizePixels);

        request.Validate();

        return request;
    }

    private void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MeshSizePixels);
    }
}
