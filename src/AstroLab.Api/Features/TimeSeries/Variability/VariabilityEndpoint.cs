using AstroLab.Api.Features.Infrastructure;
using AstroLab.Core.TimeSeries;
using AstroLab.Infrastructure.Storage;

namespace AstroLab.Api.Features.TimeSeries.Variability;

/// <summary>Calculates variability statistics (mean, median, standard deviation, amplitude, RMS, MAD) for a staged light curve.</summary>
internal sealed class VariabilityEndpoint : IApiEndpoint<MapTimeSeriesEndpoints>
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/{fileId}/variability", GetVariabilityAsync)
            .WithSummary("Reports time-series variability statistics for a staged light curve.");
    }

    private static async Task<IResult> GetVariabilityAsync(string fileId, FitsDatasetReader datasetReader, CancellationToken cancellationToken)
    {
        var lightCurveResult = await datasetReader.LoadLightCurveAsync(fileId, cancellationToken);

        if (lightCurveResult.IsFailure)
        {
            return lightCurveResult.Error.ToProblem();
        }

        var data = lightCurveResult.Value;

        var analyzeResult = LightCurveVariabilityAnalyzer.Analyze(data.Flux);

        return analyzeResult.ToApiResult(stats => TypedResults.Ok(VariabilityResponse.Create(
            fileId, stats.Mean, stats.Median, stats.StandardDeviation, stats.Amplitude, stats.Rms, stats.MedianAbsoluteDeviation)));
    }
}
