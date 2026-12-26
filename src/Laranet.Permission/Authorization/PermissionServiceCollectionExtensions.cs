using Laranet.Permission;
using Laranet.Permission.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the optional Identity-based Laranet permission integration.
/// </summary>
public static class PermissionServiceCollectionExtensions
{
    /// <summary>
    /// Adds permission storage, services, cache, and ASP.NET Core Authorization
    /// integration using <typeparamref name="TContext"/>.
    /// </summary>
    /// <typeparam name="TContext">The application's Identity DbContext implementing <see cref="IPermissionDbContext"/>.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional permission options.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddLaranetPermissions<TContext>(
        this IServiceCollection services,
        Action<PermissionOptions>? configure = null)
        where TContext : DbContext, IPermissionDbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configure is not null)
        {
            services.Configure(configure);
        }
        else
        {
            services.AddOptions<PermissionOptions>();
        }

        // Register before AddAuthorization so our policy provider wins over the
        // default add-if-absent provider; explicit AuthorizationOptions policies
        // are still honoured first by PermissionPolicyProvider.
        services.TryAddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddAuthorization();
        services.AddMemoryCache();

        services.TryAddSingleton<PermissionCache>();
        services.TryAddEnumerable(
            ServiceDescriptor.Scoped<IAuthorizationHandler, PermissionAuthorizationHandler>());
        services.TryAddScoped<IPermissionStore, EfCorePermissionStore<TContext>>();
        services.TryAddScoped<IPermissionService, PermissionService>();
        services.TryAddScoped<IPermissionInspectionService, EfCorePermissionInspectionService<TContext>>();

        return services;
    }
}
