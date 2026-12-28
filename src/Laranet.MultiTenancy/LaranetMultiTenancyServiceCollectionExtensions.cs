using Laranet.MultiTenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the optional Laranet multi-tenancy primitives.
/// </summary>
public static class LaranetMultiTenancyServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ITenantContext"/>, <see cref="ITenantResolver"/> (claim-based
    /// by default), options binding, and the tenant catalog service. Explicit
    /// <paramref name="configure"/> callbacks run after configuration binding.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Optional configuration containing the <c>MultiTenancy</c> section.</param>
    /// <param name="configure">Optional programmatic options configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddLaranetMultiTenancy(
        this IServiceCollection services,
        IConfiguration? configuration = null,
        Action<MultiTenancyOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configuration is not null)
        {
            services.Configure<MultiTenancyOptions>(
                configuration.GetSection(MultiTenancyOptions.SectionName));
        }

        if (configure is not null)
        {
            services.Configure(configure);
        }

        if (configuration is null && configure is null)
        {
            services.AddOptions<MultiTenancyOptions>();
        }

        services.TryAddSingleton<IHttpContextAccessor, HttpContextAccessor>();
        services.TryAddSingleton<ITenantContextAccessor, HttpTenantContextAccessor>();
        services.TryAddSingleton<ITenantResolver, ClaimTenantResolver>();
        services.TryAddScoped<TenantContext>();
        services.TryAddScoped<ITenantContext>(provider =>
            provider.GetRequiredService<TenantContext>());
        services.TryAddScoped<ITenantService, TenantService>();

        return services;
    }
}
