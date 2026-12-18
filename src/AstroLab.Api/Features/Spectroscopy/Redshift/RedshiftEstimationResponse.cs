namespace AstroLab.Api.Features.Spectroscopy.Redshift;

internal sealed record RedshiftEstimationResponse
{
    private RedshiftEstimationResponse(string fileId, double redshift, double? uncertainty, string method)
    {
        FileId = fileId;
        Redshift = redshift;
        Uncertainty = uncertainty;
        Method = method;
    }

    public string FileId { get; }

    public double Redshift { get; }
    
    public double? Uncertainty { get; }
    
    public string Method { get; }

    public static RedshiftEstimationResponse Create(string fileId, double redshift, double? uncertainty, string method)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileId);

        ArgumentException.ThrowIfNullOrWhiteSpace(method);

        return new RedshiftEstimationResponse(fileId, redshift, uncertainty, method);
    }
}
