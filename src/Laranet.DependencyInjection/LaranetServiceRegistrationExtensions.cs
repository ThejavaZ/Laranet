using System.Reflection;
using Laranet.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Opt-in convention-based registration of application repositories and services.
/// </summary>
/// <remarks>
/// This helper never owns the application lifecycle and never replaces
/// <see cref="IServiceCollection"/>. Validators are registered by
/// <c>AddLaranetValidation</c>, and <c>DbContext</c> types must be registered
/// explicitly with EF Core. See ADR-0020 for the registration rules.
/// </remarks>
public static class LaranetServiceRegistrationExtensions
{
    /// <summary>
    /// Registers convention-matching repositories and services from the entry assembly.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddLaranet(this IServiceCollection services) =>
        AddLaranet(services, _ => { });

    /// <summary>
    /// Registers convention-matching repositories and services from the supplied
    /// assemblies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assemblies">The assemblies to scan.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="assemblies"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection AddLaranet(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        return AddLaranet(services, options => options.Assemblies = assemblies);
    }

    /// <summary>
    /// Registers convention-matching repositories and services using custom options.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the scanning options.</param>
    /// <returns>The same service collection for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No entry assembly is available, multiple implementations cause ambiguity, or a
    /// convention contract is already registered as a singleton.
    /// </exception>
    public static IServiceCollection AddLaranet(
        this IServiceCollection services,
        Action<LaranetDependencyInjectionOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var options = new LaranetDependencyInjectionOptions();
        configure(options);

        var assemblies = options.Assemblies is { Count: > 0 }
            ? options.Assemblies
            : [Assembly.GetEntryAssembly()
                ?? throw new InvalidOperationException(
                    "No entry assembly was found. Pass the assemblies to scan explicitly " +
                    "with AddLaranet(typeof(Program).Assembly).")];

        ConventionServiceScanner.Register(services, assemblies, options);

        return services;
    }
}
