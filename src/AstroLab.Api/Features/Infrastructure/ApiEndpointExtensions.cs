using System.Reflection;

namespace AstroLab.Api.Features.Infrastructure;

/// <summary>Finds every <see cref="IApiEndpoint"/> and maps it, so a new endpoint is not registered by hand.</summary>
internal static class ApiEndpointExtensions
{
    extension(IEndpointRouteBuilder app)
    {
        /// <summary>Maps every endpoint in this assembly.</summary>
        internal void MapApiEndpoints()
        {
            app.MapApiEndpoints(typeof(IApiEndpoint).Assembly);
        }

        /// <summary>
        /// Maps every endpoint in <paramref name="assembly"/>. An endpoint that names a group is mapped
        /// onto that group, which is created once and shared by all of its endpoints. Endpoints are
        /// created in name order so startup is the same every time; routing then picks by precedence, not
        /// by the order they were mapped.
        /// </summary>
        private void MapApiEndpoints(Assembly assembly)
        {
            var groups = new Dictionary<Type, RouteGroupBuilder>();

            foreach (var endpointType in EndpointTypes(assembly))
            {
                var endpoint = Activator.CreateInstance(endpointType) as IApiEndpoint
                    ?? throw new InvalidOperationException(
                        $"{endpointType.FullName} could not be created. An endpoint needs a public parameterless constructor.");

                if (GroupTypeOf(endpointType) is not { } groupType)
                {
                    endpoint.MapEndpoint(app);

                    continue;
                }

                if (!groups.TryGetValue(groupType, out var group))
                {
                    var definition = Activator.CreateInstance(groupType) as IApiEndpointGroup
                        ?? throw new InvalidOperationException(
                            $"{groupType.FullName} could not be created. A group needs a public parameterless constructor.");

                    group = definition.MapGroup(app);
                    groups[groupType] = group;
                }

                endpoint.MapEndpoint(group);
            }
        }
    }

    internal static IEnumerable<Type> EndpointTypes(Assembly assembly)
    {
        return assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && typeof(IApiEndpoint).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal);
    }

    /// <summary>The group an endpoint names through <see cref="IApiEndpoint{TGroup}"/>, or null when it has none.</summary>
    internal static Type? GroupTypeOf(Type endpointType)
    {
        return endpointType.GetInterfaces()
            .FirstOrDefault(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IApiEndpoint<>))
            ?.GetGenericArguments()[0];
    }
}
