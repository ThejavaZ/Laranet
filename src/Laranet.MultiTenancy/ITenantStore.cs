using Laranet.MultiTenancy.Entities;

namespace Laranet.MultiTenancy;

/// <summary>Persistence boundary for the tenant catalog.</summary>
public interface ITenantStore
{
    /// <summary>Gets every tenant, ordered by name.</summary>
    Task<IReadOnlyList<Tenant>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Finds a tenant by its identifier.</summary>
    Task<Tenant?> FindByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Finds a tenant by its slug.</summary>
    Task<Tenant?> FindBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Persists a new tenant.</summary>
    Task<Tenant> CreateAsync(Tenant tenant, CancellationToken cancellationToken = default);

    /// <summary>Updates an existing tenant.</summary>
    Task<Tenant> UpdateAsync(Tenant tenant, CancellationToken cancellationToken = default);

    /// <summary>Deletes a tenant.</summary>
    Task DeleteAsync(Tenant tenant, CancellationToken cancellationToken = default);
}
