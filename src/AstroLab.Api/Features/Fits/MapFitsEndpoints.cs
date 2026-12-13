using AstroLab.Api.Features.Infrastructure;

namespace AstroLab.Api.Features.Fits;

/// <summary>The Fits feature area: route prefix <c>/api/fits</c>, shared by its endpoints.</summary>
internal sealed class MapFitsEndpoints : IApiEndpointGroup
{
    public RouteGroupBuilder MapGroup(IEndpointRouteBuilder app)
    {
        return app.MapGroup("/api/fits").WithTags("Fits");
    }
}
