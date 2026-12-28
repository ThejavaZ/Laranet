using Laranet.MultiTenancy.Entities;

namespace Laranet.MultiTenancy;

/// <summary>Tenant catalog use cases.</summary>
public interface ITenantService
{
    /// <summary>Lists tenants.</summary>
    Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Finds a tenant by identifier.</summary>
    Task<Tenant?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Creates a tenant; throws <see cref="InvalidOperationException"/> on duplicates.</summary>
    Task<Tenant> CreateAsync(
        string id,
        string name,
        string? slug,
        CancellationToken cancellationToken = default);

    /// <summary>Updates a tenant's name, slug, and active state.</summary>
    Task<Tenant?> UpdateAsync(
        string id,
        string name,
        string? slug,
        bool isActive,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes a tenant by identifier.</summary>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
