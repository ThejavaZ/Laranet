using {{RootNamespace}}.App.Middleware;

namespace {{RootNamespace}}.Config;

/// <summary>
/// Builds the HTTP pipeline. One entry per middleware, in execution order.
/// </summary>
public static class MiddlewareConfig
{
    /// <summary>
    /// Adds the application middleware. Keep this list short and readable: it is the
    /// only place that shows the order in which requests are handled.
    /// </summary>
    public static WebApplication UseMiddlewareConfiguration(this WebApplication app)
    {
        app.UseMiddleware<ErrorHandlingMiddleware>();

        if (app.Environment.IsDevelopment())
        {
            app.UseOpenApiConfig();
        }

        app.UseHttpsRedirection();
        app.UseStaticFiles();
        app.UseCors(CorsConfig.PolicyName);
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        return app;
    }
}
