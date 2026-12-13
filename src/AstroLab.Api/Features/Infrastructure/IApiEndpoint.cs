namespace AstroLab.Api.Features.Infrastructure;

/// <summary>
/// One route the API exposes. <c>MapApiEndpoints</c> finds every implementation and calls
/// <see cref="MapEndpoint"/>, so a new endpoint is a new class and needs no registration.
/// <para>
/// Takes an <see cref="IEndpointRouteBuilder"/> and not a <c>WebApplication</c>, because an endpoint
/// that belongs to a group is mapped onto that group (its prefix and tags), and a group builder is
/// not a <c>WebApplication</c>.
/// </para>
/// </summary>
internal interface IApiEndpoint
{
    /// <summary>Maps this endpoint's routes onto <paramref name="app"/>, which is its group when it has one.</summary>
    void MapEndpoint(IEndpointRouteBuilder app);
}

/// <summary>
/// An <see cref="IApiEndpoint"/> that belongs to the group <typeparamref name="TGroup"/>, which
/// supplies the route prefix and tags. The group is named in the type so the link is checked by the
/// compiler and not inferred from a namespace.
/// </summary>
/// <typeparam name="TGroup">The group definition, such as <c>MapImagesEndpoints</c>.</typeparam>
internal interface IApiEndpoint<TGroup> : IApiEndpoint
    where TGroup : IApiEndpointGroup, new()
{
}
