using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PriceSense.Api.Abstractions.Endpoints;

namespace PriceSense.Api.Extensions;

public static class EndpointExtensions
{
    /// <summary>
    /// One reflection pass at startup. In exchange, adding a slice never requires editing a shared
    /// file, which removes the most common "it builds but the route 404s" mistake.
    /// </summary>
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        ServiceDescriptor[] descriptors = assembly
            .DefinedTypes
            .Where(type => type is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false }
                           && type.IsAssignableTo(typeof(IEndpoint)))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type))
            .ToArray();

        services.TryAddEnumerable(descriptors);

        return services;
    }

    public static IApplicationBuilder MapEndpoints(
        this WebApplication app,
        RouteGroupBuilder? routeGroup = null)
    {
        IEndpointRouteBuilder builder = routeGroup is null ? app : routeGroup;

        foreach (IEndpoint endpoint in app.Services.GetRequiredService<IEnumerable<IEndpoint>>())
        {
            endpoint.MapEndpoint(builder);
        }

        return app;
    }
}
