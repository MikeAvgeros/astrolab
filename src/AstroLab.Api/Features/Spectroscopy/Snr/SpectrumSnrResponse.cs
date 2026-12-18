using System.Collections.Immutable;

namespace AstroLab.Api.Features.Spectroscopy.Snr;

internal sealed record SpectrumSnrResponse
{
    private SpectrumSnrResponse(string fileId, double overallSnr, ImmutableList<double> perSampleSnr)
    {
        FileId = fileId;
        OverallSnr = overallSnr;
        PerSampleSnr = perSampleSnr;
    }

    public string FileId { get; }

    public double OverallSnr { get; }

    public ImmutableList<double> PerSampleSnr { get; }

    public static SpectrumSnrResponse Create(string fileId, double overallSnr, ImmutableList<double> perSampleSnr)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileId);

        return new SpectrumSnrResponse(fileId, overallSnr, perSampleSnr);
    }
}
