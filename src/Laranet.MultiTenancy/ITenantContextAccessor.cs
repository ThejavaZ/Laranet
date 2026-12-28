namespace Laranet.MultiTenancy;

/// <summary>
/// Singleton accessor used by EF Core query-filter composition to read the scoped
/// <see cref="ITenantContext"/> of the current request. Application code should inject
/// <see cref="ITenantContext"/> directly instead.
/// </summary>
public interface ITenantContextAccessor
{
    /// <summary>Gets the current tenant identifier, or <see langword="null"/>.</summary>
    string? CurrentTenantId { get; }
}
