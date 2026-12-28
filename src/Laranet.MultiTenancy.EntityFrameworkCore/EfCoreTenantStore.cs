using Laranet.MultiTenancy.Entities;
using Microsoft.EntityFrameworkCore;

namespace Laranet.MultiTenancy;

/// <summary>
/// EF Core <see cref="ITenantStore"/> for a <see cref="DbContext"/> implementing
/// <see cref="ITenantDbContext"/>.
/// </summary>
/// <typeparam name="TContext">The application's Identity/tenant DbContext.</typeparam>
/// <param name="db">The application's DbContext.</param>
public sealed class EfCoreTenantStore<TContext>(TContext db) : ITenantStore
    where TContext : DbContext, ITenantDbContext
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<Tenant>> GetAllAsync(
        CancellationToken cancellationToken = default) =>
        await db.Tenants
            .AsNoTracking()
            .OrderBy(tenant => tenant.Name)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Tenant?> FindByIdAsync(
        string id,
        CancellationToken cancellationToken = default) =>
        db.Tenants.FirstOrDefaultAsync(tenant => tenant.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Tenant?> FindBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default) =>
        db.Tenants.FirstOrDefaultAsync(tenant => tenant.Slug == slug, cancellationToken);

    /// <inheritdoc />
    public async Task<Tenant> CreateAsync(
        Tenant tenant,
        CancellationToken cancellationToken = default)
    {
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(cancellationToken);

        return tenant;
    }

    /// <inheritdoc />
    public async Task<Tenant> UpdateAsync(
        Tenant tenant,
        CancellationToken cancellationToken = default)
    {
        db.Tenants.Update(tenant);
        await db.SaveChangesAsync(cancellationToken);

        return tenant;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(
        Tenant tenant,
        CancellationToken cancellationToken = default)
    {
        db.Tenants.Remove(tenant);
        await db.SaveChangesAsync(cancellationToken);
    }
}
