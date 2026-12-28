using Laranet.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the optional EF Core adapter for Laranet multi-tenancy.
/// </summary>
public static class LaranetMultiTenancyEntityFrameworkCoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ITenantStore"/>, the save-time tenant validation
    /// interceptor, and its <c>DbContext</c> options configuration for
    /// <typeparamref name="TContext"/>. Call after <c>AddDbContext&lt;TContext&gt;()</c>.
    /// </summary>
    /// <typeparam name="TContext">The application's DbContext implementing <see cref="ITenantDbContext"/>.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddLaranetMultiTenancyEntityFrameworkCore<TContext>(
        this IServiceCollection services)
        where TContext : DbContext, ITenantDbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddScoped<ITenantStore, EfCoreTenantStore<TContext>>();
        services.TryAddScoped<TenantSaveChangesInterceptor>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<
            IDbContextOptionsConfiguration<TContext>,
            TenantDbContextOptionsConfiguration<TContext>>());

        return services;
    }
}
