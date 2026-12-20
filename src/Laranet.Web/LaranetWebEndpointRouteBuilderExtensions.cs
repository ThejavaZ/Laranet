using Microsoft.AspNetCore.Routing;

namespace Laranet.Web;

/// <summary>
/// Maps routes declared with the <see cref="Route"/> facade.
/// </summary>
public static class LaranetWebEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Collects the declarations made in <paramref name="configure"/> and maps them as
    /// native ASP.NET Core endpoints.
    /// </summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    /// <param name="configure">Declares the routes.</param>
    /// <returns>The same route builder so calls can be chained.</returns>
    public static IEndpointRouteBuilder MapLaranetRoutes(
        this IEndpointRouteBuilder endpoints,
        Action configure)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(configure);

        using var scope = RouteScope.Begin();

        configure();

        foreach (var definition in scope.Routes)
        {
            definition.Map(endpoints);
        }

        return endpoints;
    }
}
