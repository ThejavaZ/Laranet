namespace Laranet.Web;

/// <summary>
/// Declares routes under a common prefix.
/// </summary>
public sealed class RouteGroup
{
    internal RouteGroup()
    {
    }

    /// <summary>Adds a GET route to the group.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The pattern relative to the group.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public RouteDefinition Get<T>(string pattern, T handler) where T : Delegate =>
        Route.Add("GET", pattern, handler);

    /// <summary>Adds a POST route to the group.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The pattern relative to the group.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public RouteDefinition Post<T>(string pattern, T handler) where T : Delegate =>
        Route.Add("POST", pattern, handler);

    /// <summary>Adds a PUT route to the group.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The pattern relative to the group.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public RouteDefinition Put<T>(string pattern, T handler) where T : Delegate =>
        Route.Add("PUT", pattern, handler);

    /// <summary>Adds a PATCH route to the group.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The pattern relative to the group.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public RouteDefinition Patch<T>(string pattern, T handler) where T : Delegate =>
        Route.Add("PATCH", pattern, handler);

    /// <summary>Adds a DELETE route to the group.</summary>
    /// <typeparam name="T">The delegate type of the handler.</typeparam>
    /// <param name="pattern">The pattern relative to the group.</param>
    /// <param name="handler">The endpoint handler.</param>
    /// <returns>The declared route.</returns>
    public RouteDefinition Delete<T>(string pattern, T handler) where T : Delegate =>
        Route.Add("DELETE", pattern, handler);

    /// <summary>Adds a nested group under an additional prefix.</summary>
    /// <param name="prefix">The prefix relative to the current group.</param>
    /// <param name="configure">Declares the nested routes.</param>
    public void Group(string prefix, Action<RouteGroup> configure) =>
        Route.Group(prefix, configure);
}
