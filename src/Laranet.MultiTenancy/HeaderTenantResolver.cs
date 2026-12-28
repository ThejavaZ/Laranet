using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Laranet.MultiTenancy;

/// <summary>
/// Opt-in <see cref="ITenantResolver"/> reading <c>X-Tenant</c> (configurable).
/// Only values listed in <see cref="MultiTenancyOptions.AllowedTenants"/> are accepted,
/// so untrusted headers cannot select another tenant.
/// </summary>
/// <param name="options">The configured multi-tenancy options.</param>
public sealed class HeaderTenantResolver(IOptions<MultiTenancyOptions> options) : ITenantResolver
{
    /// <inheritdoc />
    public Task<string?> ResolveAsync(
        HttpContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!context.Request.Headers.TryGetValue(
                options.Value.HeaderName,
                out var headerValues))
        {
            return Task.FromResult<string?>(null);
        }

        var value = headerValues.ToString().Trim();

        if (value.Length == 0 ||
            !options.Value.AllowedTenants.Contains(value, StringComparer.Ordinal))
        {
            return Task.FromResult<string?>(null);
        }

        return Task.FromResult<string?>(value);
    }
}
