namespace Laranet.MultiTenancy;

/// <summary>
/// Design-time / no-request accessor that always reports an unresolved tenant.
/// Used when a database context is constructed outside an HTTP request (for example by
/// <c>dotnet ef migrations</c>). This type intentionally has no dependency on EF Core.
/// </summary>
public sealed class EmptyTenantContextAccessor : ITenantContextAccessor
{
    /// <summary>Shared design-time instance.</summary>
    public static EmptyTenantContextAccessor Instance { get; } = new();

    /// <inheritdoc />
    public string? CurrentTenantId => null;
}
