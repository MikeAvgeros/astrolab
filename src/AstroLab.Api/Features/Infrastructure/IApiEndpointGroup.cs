namespace AstroLab.Api.Features.Infrastructure;

/// <summary>
/// A feature area such as Images: one route prefix and one set of tags shared by its endpoints.
/// <c>MapApiEndpoints</c> creates the group once and maps each of its endpoints onto it.
/// </summary>
internal interface IApiEndpointGroup
{
    /// <summary>Creates the route group, for example <c>app.MapGroup("/api/images").WithTags("Images")</c>.</summary>
    RouteGroupBuilder MapGroup(IEndpointRouteBuilder app);
}
