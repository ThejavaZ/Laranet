namespace Laranet.MultiTenancy;

/// <summary>
/// Scoped tenant context for the current logical request or unit of work.
/// </summary>
public interface ITenantContext
{
    /// <summary>The resolved tenant identifier, or <see langword="null"/>.</summary>
    string? TenantId { get; }

    /// <summary>Whether a non-empty tenant identifier is available.</summary>
    bool IsResolved { get; }
}
