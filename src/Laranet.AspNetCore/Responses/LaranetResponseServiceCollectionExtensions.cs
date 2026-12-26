using Laranet.AspNetCore.Responses;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Opt-in registration for standardized Laranet HTTP responses.
/// </summary>
public static class LaranetResponseServiceCollectionExtensions
{
    /// <summary>
    /// Registers optional response options and the validation mapping filter. Native
    /// responses remain the default; validation mapping is disabled unless configured.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional response options.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddLaranetResponses(
        this IServiceCollection services,
        Action<LaranetResponseOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configure is not null)
        {
            services.Configure(configure);
        }
        else
        {
            services.AddOptions<LaranetResponseOptions>();
        }

        services.AddTransient<LaranetValidationResponseFilter>();
        services.AddControllers(
            options => options.Filters.AddService<LaranetValidationResponseFilter>());

        return services;
    }
}
