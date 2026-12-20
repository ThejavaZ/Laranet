namespace Laranet.Web;

/// <summary>
/// Holds the routes declared inside one <c>MapLaranetRoutes</c> callback.
/// </summary>
public sealed class RouteScope : IDisposable
{
    private static readonly AsyncLocal<RouteScope?> Current = new();
    private readonly RouteScope? previous;
    private readonly List<RouteDefinition> routes = [];
    private readonly Stack<string> prefixes = new();

    private RouteScope()
    {
        previous = Current.Value;
        Current.Value = this;
    }

    /// <summary>
    /// Gets the routes declared in this scope, in declaration order.
    /// </summary>
    public IReadOnlyList<RouteDefinition> Routes => routes;

    internal static RouteScope Active =>
        Current.Value ?? throw new InvalidOperationException(
            "Route declarations are only valid inside MapLaranetRoutes(...).");

    internal string Prefix => prefixes.Count == 0 ? string.Empty : prefixes.Peek();

    /// <summary>
    /// Starts a new declaration scope. <c>MapLaranetRoutes</c> does this automatically;
    /// callers only need it when inspecting declarations directly.
    /// </summary>
    /// <returns>The new scope, which must be disposed.</returns>
    public static RouteScope Begin() => new();

    internal void Add(RouteDefinition definition) => routes.Add(definition);

    internal IDisposable Enter(string prefix)
    {
        prefixes.Push(RoutePath.Combine(Prefix, prefix));
        return new PrefixLease(this);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Current.Value = previous;
    }

    private sealed class PrefixLease(RouteScope scope) : IDisposable
    {
        public void Dispose() => scope.prefixes.Pop();
    }
}
