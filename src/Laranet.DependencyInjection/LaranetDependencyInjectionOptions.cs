using System.Reflection;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Configures opt-in, convention-based registration of application repositories and
/// services. Explicit registrations in <see cref="IServiceCollection"/> always win.
/// </summary>
public sealed class LaranetDependencyInjectionOptions
{
    /// <summary>
    /// Assemblies to scan. When <see langword="null"/> or empty, the application's
    /// entry assembly is scanned.
    /// </summary>
    public IReadOnlyList<Assembly>? Assemblies { get; set; }

    /// <summary>
    /// Registers concrete <c>&lt;Name&gt;Repository</c> classes implementing
    /// <c>I&lt;Name&gt;Repository</c> as scoped. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ScanRepositories { get; set; } = true;

    /// <summary>
    /// Registers concrete <c>&lt;Name&gt;Service</c> classes implementing
    /// <c>I&lt;Name&gt;Service</c> as scoped. Defaults to <see langword="true"/>.
    /// </summary>
    public bool ScanServices { get; set; } = true;

    /// <summary>
    /// Allows multiple concrete implementations of the same contract to be registered
    /// instead of failing with an ambiguity error. Defaults to <see langword="false"/>.
    /// </summary>
    public bool AllowMultipleImplementations { get; set; }

    /// <summary>Concrete types excluded from convention registration.</summary>
    public ICollection<Type> ExcludedTypes { get; } = new HashSet<Type>();

    /// <summary>
    /// Excludes <typeparamref name="TType"/> from convention registration.
    /// </summary>
    /// <typeparam name="TType">The concrete type to exclude.</typeparam>
    /// <returns>The options instance for chaining.</returns>
    public LaranetDependencyInjectionOptions Exclude<TType>() => Exclude(typeof(TType));

    /// <summary>
    /// Excludes <paramref name="type"/> from convention registration.
    /// </summary>
    /// <param name="type">The concrete type to exclude.</param>
    /// <returns>The options instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
    public LaranetDependencyInjectionOptions Exclude(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        ExcludedTypes.Add(type);

        return this;
    }
}
