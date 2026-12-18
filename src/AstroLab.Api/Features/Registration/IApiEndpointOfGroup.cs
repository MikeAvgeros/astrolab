namespace AstroLab.Api.Features.Registration;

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
