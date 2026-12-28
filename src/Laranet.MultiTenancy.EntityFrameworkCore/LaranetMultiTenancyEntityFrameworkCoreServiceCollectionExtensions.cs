using Laranet.MultiTenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the optional EF Core adapter for Laranet multi-tenancy.
/// </summary>
public static class LaranetMultiTenancyEntityFrameworkCoreServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ITenantStore"/> and the save-time tenant validation
    /// interceptor for <typeparamref name="TContext"/>. Call after registering the
    /// application's <see cref="DbContext"/>.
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
        services.AddOptions<DbContextOptions<TContext>>()
            .Configure<IServiceProvider>((options, provider) =>
                new DbContextOptionsBuilder<TContext>(options)
                    .AddInterceptors(
                        provider.GetRequiredService<TenantSaveChangesInterceptor>()));

        return services;
    }
}
