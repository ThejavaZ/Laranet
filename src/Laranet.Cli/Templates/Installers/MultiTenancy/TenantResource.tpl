using Laranet.MultiTenancy.Entities;

namespace {{Namespace}}.App.Http.Contracts;

/// <summary>What the API exposes about a tenant.</summary>
public sealed record TenantResource
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string? Slug { get; init; }

    public bool IsActive { get; init; }

    /// <summary>Projects a tenant onto its public API surface.</summary>
    public static TenantResource FromEntity(Tenant tenant) => new()
    {
        Id = tenant.Id,
        Name = tenant.Name,
        Slug = tenant.Slug,
        IsActive = tenant.IsActive,
    };
}
