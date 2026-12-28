using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Laranet.MultiTenancy;

/// <summary>
/// Reads the scoped <see cref="ITenantContext"/> from the current
/// <see cref="HttpContext"/>. Safe as a singleton because it never stores tenant state.
/// </summary>
public sealed class HttpTenantContextAccessor(IHttpContextAccessor httpContextAccessor)
    : ITenantContextAccessor
{
    /// <inheritdoc />
    public string? CurrentTenantId =>
        httpContextAccessor.HttpContext?.RequestServices
            .GetService<ITenantContext>()?.TenantId;
}
