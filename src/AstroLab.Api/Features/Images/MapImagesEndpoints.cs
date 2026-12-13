using AstroLab.Api.Features.Infrastructure;

namespace AstroLab.Api.Features.Images;

/// <summary>The Images feature area: route prefix <c>/api/images</c>, shared by its endpoints.</summary>
internal sealed class MapImagesEndpoints : IApiEndpointGroup
{
    public RouteGroupBuilder MapGroup(IEndpointRouteBuilder app)
    {
        return app.MapGroup("/api/images").WithTags("Images");
    }
}
