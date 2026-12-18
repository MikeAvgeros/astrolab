namespace AstroLab.Api.Features.Images.Snr;

internal sealed record ImageSnrResponse
{
    private ImageSnrResponse(string fileId, double netFlux, double fluxUncertainty, double signalToNoiseRatio)
    {
        FileId = fileId;
        NetFlux = netFlux;
        FluxUncertainty = fluxUncertainty;
        SignalToNoiseRatio = signalToNoiseRatio;
    }

    public string FileId { get; }

    public double NetFlux { get; }

    public double FluxUncertainty { get; }

    public double SignalToNoiseRatio { get; }

    public static ImageSnrResponse Create(string fileId, double netFlux, double fluxUncertainty, double signalToNoiseRatio)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileId);

        return new ImageSnrResponse(fileId, netFlux, fluxUncertainty, signalToNoiseRatio);
    }
}
