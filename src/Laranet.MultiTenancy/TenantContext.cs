namespace Laranet.MultiTenancy;

/// <summary>Default scoped <see cref="ITenantContext"/> populated by the resolution middleware.</summary>
public sealed class TenantContext : ITenantContext
{
    /// <inheritdoc />
    public string? TenantId { get; internal set; }

    /// <inheritdoc />
    public bool IsResolved => !string.IsNullOrWhiteSpace(TenantId);
}
