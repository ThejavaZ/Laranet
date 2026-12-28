using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Laranet.MultiTenancy;

/// <summary>
/// Resolves the tenant once per request into the scoped <see cref="TenantContext"/> and,
/// when <see cref="MultiTenancyOptions.RequireTenant"/> is enabled, fails closed with
/// 401 (anonymous) or 403 (authenticated without a tenant).
/// </summary>
/// <param name="next">The next middleware.</param>
/// <param name="resolver">The tenant resolver.</param>
/// <param name="options">The configured options.</param>
/// <param name="context">The scoped tenant context.</param>
public sealed class TenantResolutionMiddleware(
    RequestDelegate next,
    ITenantResolver resolver,
    IOptions<MultiTenancyOptions> options,
    TenantContext context)
{
    /// <summary>Resolves the tenant and invokes the next middleware.</summary>
    public async Task InvokeAsync(HttpContext httpContext)
    {
        var tenantId = await resolver.ResolveAsync(
            httpContext,
            httpContext.RequestAborted);
        context.TenantId = string.IsNullOrWhiteSpace(tenantId) ? null : tenantId.Trim();

        if (options.Value.RequireTenant && !context.IsResolved)
        {
            httpContext.Response.StatusCode = httpContext.User.Identity?.IsAuthenticated == true
                ? StatusCodes.Status403Forbidden
                : StatusCodes.Status401Unauthorized;

            return;
        }

        await next(httpContext);
    }
}
