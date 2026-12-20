using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Laranet.Web;

/// <summary>
/// Describes one endpoint declared with the <see cref="Route"/> facade.
/// </summary>
public sealed class RouteDefinition
{
    private readonly List<Action<RouteHandlerBuilder>> conventions = [];

    internal RouteDefinition(string method, string pattern, Delegate handler)
    {
        Method = method;
        Pattern = pattern;
        Handler = handler;
    }

    /// <summary>Gets the HTTP method.</summary>
    public string Method { get; }

    /// <summary>Gets the full route pattern, including any group prefix.</summary>
    public string Pattern { get; }

    /// <summary>Gets the handler delegate.</summary>
    public Delegate Handler { get; }

    /// <summary>Gets the endpoint name, when one was set.</summary>
    public string? EndpointName { get; private set; }

    /// <summary>Sets the endpoint name.</summary>
    /// <param name="name">The name used for link generation.</param>
    /// <returns>The same definition so calls can be chained.</returns>
    public RouteDefinition Name(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        EndpointName = name;
        conventions.Add(builder => builder.WithName(name));

        return this;
    }

    /// <summary>
    /// Adds an endpoint filter, which is the native equivalent of per-route middleware.
    /// </summary>
    /// <param name="filter">The filter to run around the handler.</param>
    /// <returns>The same definition so calls can be chained.</returns>
    public RouteDefinition Middleware(
        Func<EndpointFilterInvocationContext, EndpointFilterDelegate, ValueTask<object?>> filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        conventions.Add(builder => builder.AddEndpointFilter(filter));

        return this;
    }

    /// <summary>Requires authorization on the endpoint.</summary>
    /// <returns>The same definition so calls can be chained.</returns>
    public RouteDefinition RequireAuthorization()
    {
        conventions.Add(builder => builder.RequireAuthorization());

        return this;
    }

    /// <summary>Adds native endpoint metadata.</summary>
    /// <param name="metadata">The metadata objects to attach.</param>
    /// <returns>The same definition so calls can be chained.</returns>
    public RouteDefinition WithMetadata(params object[] metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        conventions.Add(builder => builder.WithMetadata(metadata));

        return this;
    }

    internal RouteHandlerBuilder Map(IEndpointRouteBuilder endpoints)
    {
        var builder = endpoints.MapMethods(Pattern, [Method], Handler);

        foreach (var convention in conventions)
        {
            convention(builder);
        }

        return builder;
    }
}
