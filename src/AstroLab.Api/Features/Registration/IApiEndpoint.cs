namespace AstroLab.Api.Features.Registration;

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
