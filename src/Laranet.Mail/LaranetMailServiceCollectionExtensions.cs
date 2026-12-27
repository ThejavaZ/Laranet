using Laranet.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers the optional Laranet mail integration.
/// </summary>
public static class LaranetMailServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IMailer"/> and the <c>Smtp</c> options section. Explicit
    /// <paramref name="configure"/> callbacks run after configuration binding.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Optional configuration containing the <c>Smtp</c> section.</param>
    /// <param name="configure">Optional programmatic options configuration.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddLaranetMail(
        this IServiceCollection services,
        IConfiguration? configuration = null,
        Action<MailOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configuration is not null)
        {
            services.Configure<MailOptions>(configuration.GetSection(MailOptions.SectionName));
        }

        if (configure is not null)
        {
            services.Configure(configure);
        }

        if (configuration is null && configure is null)
        {
            services.AddOptions<MailOptions>();
        }

        services.TryAddSingleton<IMailViewRenderer, RazorMailViewRenderer>();
        services.TryAddSingleton<IMailer, SmtpMailer>();

        return services;
    }
}
