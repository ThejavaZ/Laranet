using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Laranet.DependencyInjection;

/// <summary>
/// Discovers concrete implementations matching the Laranet repository/service
/// convention and registers them as scoped without overriding explicit registrations.
/// </summary>
internal static class ConventionServiceScanner
{
    private const string RepositorySuffix = "Repository";
    private const string ServiceSuffix = "Service";
    private const string ValidatorPrefix = "IValidator`";

    public static void Register(
        IServiceCollection services,
        IReadOnlyList<Assembly> assemblies,
        LaranetDependencyInjectionOptions options)
    {
        var explicitContracts = services
            .Select(descriptor => descriptor.ServiceType)
            .ToHashSet();
        var singletonContracts = services
            .Where(descriptor => descriptor.Lifetime == ServiceLifetime.Singleton)
            .Select(descriptor => descriptor.ServiceType)
            .ToHashSet();

        var candidates = new Dictionary<Type, List<Type>>();

        foreach (var assembly in assemblies)
        {
            foreach (var type in GetLoadableTypes(assembly))
            {
                if (!IsConventionCandidate(type, options))
                {
                    continue;
                }

                var contract = FindContract(type);

                if (contract is null)
                {
                    continue;
                }

                if (singletonContracts.Contains(contract))
                {
                    throw new InvalidOperationException(
                        $"'{contract.FullName}' is registered as Singleton, but " +
                        $"'{type.FullName}' is discovered by convention as Scoped. " +
                        "Register the implementation explicitly or exclude it with " +
                        "options.Exclude<T>() to avoid a captive dependency.");
                }

                if (explicitContracts.Contains(contract))
                {
                    continue;
                }

                if (!candidates.TryGetValue(contract, out var implementations))
                {
                    implementations = [];
                    candidates[contract] = implementations;
                }

                implementations.Add(type);
            }
        }

        foreach (var (contract, implementations) in candidates)
        {
            var distinct = implementations.Distinct().ToArray();

            if (distinct.Length > 1 && !options.AllowMultipleImplementations)
            {
                throw new InvalidOperationException(
                    $"Multiple implementations of '{contract.FullName}' were found: " +
                    $"{string.Join(", ", distinct.Select(type => type.FullName))}. " +
                    "Register one explicitly, exclude one with options.Exclude<T>(), " +
                    "or set AllowMultipleImplementations = true.");
            }

            foreach (var implementation in distinct)
            {
                services.TryAddEnumerable(ServiceDescriptor.Scoped(contract, implementation));
            }
        }
    }

    private static bool IsConventionCandidate(
        Type type,
        LaranetDependencyInjectionOptions options)
    {
        if (!type.IsClass ||
            type.IsAbstract ||
            type.IsGenericTypeDefinition ||
            type.IsNested ||
            Attribute.IsDefined(type, typeof(CompilerGeneratedAttribute)) ||
            options.ExcludedTypes.Contains(type))
        {
            return false;
        }

        if (InheritsDbContext(type) || ImplementsValidator(type))
        {
            return false;
        }

        var isRepository = options.ScanRepositories &&
            type.Name.EndsWith(RepositorySuffix, StringComparison.Ordinal);
        var isService = options.ScanServices &&
            type.Name.EndsWith(ServiceSuffix, StringComparison.Ordinal);

        return isRepository || isService;
    }

    private static Type? FindContract(Type type)
    {
        var expectedName = "I" + type.Name;

        return type.GetInterfaces()
            .FirstOrDefault(candidate =>
                !candidate.IsGenericType &&
                string.Equals(candidate.Name, expectedName, StringComparison.Ordinal));
    }

    private static bool InheritsDbContext(Type type)
    {
        var current = type.BaseType;

        while (current is not null)
        {
            if (current.Name == "DbContext" ||
                current.Name.StartsWith("IdentityDbContext", StringComparison.Ordinal))
            {
                return true;
            }

            current = current.BaseType;
        }

        return false;
    }

    private static bool ImplementsValidator(Type type)
    {
        return type.GetInterfaces()
            .Any(candidate => candidate.Name.StartsWith(ValidatorPrefix, StringComparison.Ordinal));
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type is not null).Cast<Type>();
        }
    }
}
