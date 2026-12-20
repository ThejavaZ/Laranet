namespace {{RootNamespace}}.Routes;

/// <summary>
/// API routes, kept apart from web routes the way <c>routes/api.php</c> and
/// <c>routes/web.php</c> are kept apart.
/// </summary>
public static class Api
{
    /// <summary>
    /// Maps the attribute-routed API controllers.
    /// </summary>
    public static IEndpointRouteBuilder MapApiRoutes(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();

        return endpoints;
    }
}
