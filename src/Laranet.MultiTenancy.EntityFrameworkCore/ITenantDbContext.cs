using Laranet.MultiTenancy.Entities;
using Microsoft.EntityFrameworkCore;

namespace Laranet.MultiTenancy;

/// <summary>
/// Contract implemented explicitly by an application's <see cref="DbContext"/> to
/// expose the tenant catalog and opt into tenant query filters.
/// </summary>
public interface ITenantDbContext
{
    /// <summary>The tenant catalog.</summary>
    DbSet<Tenant> Tenants { get; }
}
