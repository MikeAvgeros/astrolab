using AstroLab.Infrastructure.Archives;

namespace AstroLab.Api.Features.Archives.Download;

internal sealed record DownloadRequest
{
    public required ArchiveSource Archive { get; init; }

    public required string DatasetId { get; init; }

    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(DatasetId);

        if (!Enum.IsDefined(Archive))
        {
            throw new ArgumentOutOfRangeException(nameof(Archive), "Unknown archive source.");
        }
    }
}
