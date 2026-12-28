using Laranet.MultiTenancy.Entities;

namespace Laranet.MultiTenancy;

/// <summary>
/// Default <see cref="ITenantService"/> over <see cref="ITenantStore"/>. Validation
/// failures throw standard <see cref="InvalidOperationException"/> exceptions.
/// </summary>
/// <param name="store">The tenant persistence boundary.</param>
public sealed class TenantService(ITenantStore store) : ITenantService
{
    /// <inheritdoc />
    public Task<IReadOnlyList<Tenant>> ListAsync(
        CancellationToken cancellationToken = default) =>
        store.GetAllAsync(cancellationToken);

    /// <inheritdoc />
    public Task<Tenant?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default) =>
        store.FindByIdAsync(id.Trim(), cancellationToken);

    /// <inheritdoc />
    public async Task<Tenant> CreateAsync(
        string id,
        string name,
        string? slug,
        CancellationToken cancellationToken = default)
    {
        var tenantId = id.Trim();
        var normalizedSlug = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim();

        if (await store.FindByIdAsync(tenantId, cancellationToken) is not null)
        {
            throw new InvalidOperationException($"Tenant '{tenantId}' already exists.");
        }

        if (normalizedSlug is not null &&
            await store.FindBySlugAsync(normalizedSlug, cancellationToken) is not null)
        {
            throw new InvalidOperationException($"Tenant slug '{normalizedSlug}' already exists.");
        }

        return await store.CreateAsync(
            new Tenant
            {
                Id = tenantId,
                Name = name.Trim(),
                Slug = normalizedSlug,
                IsActive = true,
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Tenant?> UpdateAsync(
        string id,
        string name,
        string? slug,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var tenant = await store.FindByIdAsync(id.Trim(), cancellationToken);

        if (tenant is null)
        {
            return null;
        }

        var normalizedSlug = string.IsNullOrWhiteSpace(slug) ? null : slug.Trim();
        var owner = normalizedSlug is null
            ? null
            : await store.FindBySlugAsync(normalizedSlug, cancellationToken);

        if (owner is not null && !string.Equals(owner.Id, tenant.Id, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Tenant slug '{normalizedSlug}' already exists.");
        }

        tenant.Name = name.Trim();
        tenant.Slug = normalizedSlug;
        tenant.IsActive = isActive;

        return await store.UpdateAsync(tenant, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        var tenant = await store.FindByIdAsync(id.Trim(), cancellationToken);

        if (tenant is null)
        {
            return false;
        }

        await store.DeleteAsync(tenant, cancellationToken);

        return true;
    }
}
