using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Laranet.MultiTenancy;

/// <summary>
/// Default <see cref="ITenantResolver"/>: reads the tenant identifier from a claim on
/// the authenticated user (native ASP.NET Core Identity).
/// </summary>
/// <param name="options">The configured multi-tenancy options.</param>
public sealed class ClaimTenantResolver(IOptions<MultiTenancyOptions> options) : ITenantResolver
{
    /// <inheritdoc />
    public Task<string?> ResolveAsync(
        HttpContext context,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var value = context.User.FindFirst(options.Value.TenantClaimType)?.Value;

        return Task.FromResult<string?>(
            string.IsNullOrWhiteSpace(value) ? null : value.Trim());
    }
}
