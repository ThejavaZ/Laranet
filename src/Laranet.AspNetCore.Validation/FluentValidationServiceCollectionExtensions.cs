using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Laranet.AspNetCore.Validation;

/// <summary>
/// Adds FluentValidation support to controller-based applications.
/// </summary>
/// <remarks>
/// The Minimal API equivalent is <c>WithFluentValidation&lt;TRequest&gt;()</c> on an
/// endpoint. Both resolve validators from the container, so validators are registered
/// once and work with either hosting model.
/// </remarks>
public static class FluentValidationServiceCollectionExtensions
{
    /// <summary>
    /// Registers every validator in <paramref name="assemblies"/> and runs them before
    /// controller actions that bind a validated type.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assemblies">
    /// The assemblies containing the validators, for example
    /// <c>typeof(Program).Assembly</c>.
    /// </param>
    /// <returns>The same service collection so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="assemblies"/> is empty.
    /// </exception>
    public static IServiceCollection AddLaranetValidation(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (assemblies.Length == 0)
        {
            throw new ArgumentException(
                "Pass the assembly that contains the validators, for example " +
                "AddLaranetValidation(typeof(Program).Assembly).",
                nameof(assemblies));
        }

        services.AddValidatorsFromAssemblies(assemblies);
        services.AddScoped<FluentValidationActionFilter>();
        services.AddControllers(options =>
            options.Filters.AddService<FluentValidationActionFilter>());

        return services;
    }
}
