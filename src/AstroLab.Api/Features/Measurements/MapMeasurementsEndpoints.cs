using AstroLab.Api.Features.Infrastructure;

namespace AstroLab.Api.Features.Measurements;

/// <summary>The Measurements feature area: route prefix <c>/api/measurements</c>, shared by its endpoints.</summary>
internal sealed class MapMeasurementsEndpoints : IApiEndpointGroup
{
    public RouteGroupBuilder MapGroup(IEndpointRouteBuilder app)
    {
        return app.MapGroup("/api/measurements").WithTags("Measurements");
    }
}
