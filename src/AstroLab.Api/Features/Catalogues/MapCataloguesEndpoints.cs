using AstroLab.Api.Features.Infrastructure;

namespace AstroLab.Api.Features.Catalogues;

/// <summary>The Catalogues feature area: route prefix <c>/api/catalogues</c>, shared by its endpoints.</summary>
internal sealed class MapCataloguesEndpoints : IApiEndpointGroup
{
    public RouteGroupBuilder MapGroup(IEndpointRouteBuilder app)
    {
        return app.MapGroup("/api/catalogues").WithTags("Catalogues");
    }
}
