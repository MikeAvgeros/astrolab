using AstroLab.Api.Features.Infrastructure;

namespace AstroLab.Api.Features.Spectroscopy;

/// <summary>The Spectroscopy feature area: route prefix <c>/api/spectroscopy</c>, shared by its endpoints.</summary>
internal sealed class MapSpectroscopyEndpoints : IApiEndpointGroup
{
    public RouteGroupBuilder MapGroup(IEndpointRouteBuilder app)
    {
        return app.MapGroup("/api/spectroscopy").WithTags("Spectroscopy");
    }
}
