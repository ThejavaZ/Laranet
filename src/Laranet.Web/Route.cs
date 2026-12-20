namespace Laranet.Web;

/// <summary>
/// Laravel-style facade for declaring ASP.NET Core endpoints.
/// </summary>
/// <remarks>
/// Declarations are only valid inside a <c>MapLaranetRoutes</c> callback. The ambient
/// scope is created and disposed by that callback, so routes never leak between
/// applications.
/// </remarks>
public static class Route
{
    /// <summary>Adds a GET route.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The route pattern.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public static RouteDefinition Get<T>(string pattern, T handler) where T : Delegate =>
        Add("GET", pattern, handler);

    /// <summary>Adds a POST route.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The route pattern.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public static RouteDefinition Post<T>(string pattern, T handler) where T : Delegate =>
        Add("POST", pattern, handler);

    /// <summary>Adds a PUT route.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The route pattern.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public static RouteDefinition Put<T>(string pattern, T handler) where T : Delegate =>
        Add("PUT", pattern, handler);

    /// <summary>Adds a PATCH route.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The route pattern.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public static RouteDefinition Patch<T>(string pattern, T handler) where T : Delegate =>
        Add("PATCH", pattern, handler);

    /// <summary>Adds a DELETE route.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The route pattern.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public static RouteDefinition Delete<T>(string pattern, T handler) where T : Delegate =>
        Add("DELETE", pattern, handler);

    /// <summary>Declares routes under a common prefix.</summary>
    /// <param name="prefix">The prefix added to every nested route.</param>
    /// <param name="configure">Declares the nested routes.</param>
    public static void Group(string prefix, Action<RouteGroup> configure)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        ArgumentNullException.ThrowIfNull(configure);

        using (RouteScope.Active.Enter(prefix))
        {
            configure(new RouteGroup());
        }
    }

    internal static RouteDefinition Add(string method, string pattern, Delegate handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);
        ArgumentNullException.ThrowIfNull(handler);

        var scope = RouteScope.Active;
        var definition = new RouteDefinition(
            method,
            RoutePath.Combine(scope.Prefix, pattern),
            handler);
        scope.Add(definition);

        return definition;
    }
}
