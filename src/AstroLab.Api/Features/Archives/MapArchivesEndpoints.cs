using AstroLab.Api.Features.Infrastructure;

namespace AstroLab.Api.Features.Archives;

/// <summary>The Archives feature area: route prefix <c>/api/archives</c>, shared by its endpoints.</summary>
internal sealed class MapArchivesEndpoints : IApiEndpointGroup
{
    public RouteGroupBuilder MapGroup(IEndpointRouteBuilder app)
    {
        return app.MapGroup("/api/archives").WithTags("Archives");
    }
}
