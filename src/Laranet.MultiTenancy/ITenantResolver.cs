using Microsoft.AspNetCore.Http;

namespace Laranet.MultiTenancy;

/// <summary>
/// Resolves the tenant identifier for a request. Implementations must fail closed
/// (return <see langword="null"/>) when the tenant cannot be trusted.
/// </summary>
public interface ITenantResolver
{
    /// <summary>Resolves the tenant identifier for <paramref name="context"/>.</summary>
    Task<string?> ResolveAsync(
        HttpContext context,
        CancellationToken cancellationToken = default);
}
