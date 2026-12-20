namespace {{RootNamespace}}.Routes;

/// <summary>
/// Web routes and view endpoints, kept apart from <see cref="Api"/>.
/// </summary>
public static class Web
{
    /// <summary>
    /// Maps the conventional MVC route. The default action serves the welcome page.
    /// </summary>
    public static IEndpointRouteBuilder MapWebRoutes(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllerRoute(
            name: "web",
            pattern: "{controller=Home}/{action=Welcome}/{id?}");
        endpoints.MapRazorPages();

        return endpoints;
    }
}
