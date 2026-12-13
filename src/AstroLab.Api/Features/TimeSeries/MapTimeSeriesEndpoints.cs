using AstroLab.Api.Features.Infrastructure;

namespace AstroLab.Api.Features.TimeSeries;

/// <summary>The TimeSeries feature area: route prefix <c>/api/timeseries</c>, shared by its endpoints.</summary>
internal sealed class MapTimeSeriesEndpoints : IApiEndpointGroup
{
    public RouteGroupBuilder MapGroup(IEndpointRouteBuilder app)
    {
        return app.MapGroup("/api/timeseries").WithTags("TimeSeries");
    }
}
