using {{RootNamespace}}.App.Middleware;
using Microsoft.AspNetCore.Authentication;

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
        app.Use(PopulateIdentityCookieAsync);
        app.UseAuthorization();
        app.UseRateLimiter();

        return app;
    }

    /// <summary>
    /// The default authentication scheme is JWT for API clients, so ASP.NET Core only
    /// authenticates the Identity cookie when an endpoint asks for it explicitly. This
    /// fills <c>HttpContext.User</c> from the cookie on every request, so shared partials
    /// and web views always see the signed-in user instead of silently signing out.
    /// </summary>
    private static async Task PopulateIdentityCookieAsync(
        HttpContext context,
        Func<Task> next)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            var result = await context.AuthenticateAsync(AuthenticationConfig.WebScheme);

            if (result.Succeeded && result.Principal is not null)
            {
                context.User = result.Principal;
            }
        }

        await next();
    }
}
