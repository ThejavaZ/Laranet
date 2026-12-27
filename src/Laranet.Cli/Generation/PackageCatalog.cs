namespace Laranet.Cli.Generation;

/// <summary>
/// Describes a Laranet package that a generated project can reference.
/// </summary>
/// <param name="Id">The NuGet package identifier.</param>
/// <param name="Aliases">The short names accepted on the command line.</param>
internal sealed record PackageDefinition(string Id, IReadOnlyList<string> Aliases);

/// <summary>
/// Resolves the packages selected with <c>--with</c>.
/// </summary>
internal static class PackageCatalog
{
    private static readonly IReadOnlyList<PackageDefinition> Packages =
    [
        new("Laranet", ["core"]),
        new("Laranet.Data", ["data"]),
        new("Laranet.EntityFrameworkCore", ["efcore"]),
        new("Laranet.AspNetCore", ["aspnetcore"]),
        new("Laranet.AspNetCore.Validation", ["validation"]),
        new("Laranet.DependencyInjection", ["di"]),
        new("Laranet.Http", ["http"]),
        new("Laranet.Mail", ["mail"]),
        new("Laranet.Permission", ["permission"]),
        new("Laranet.Web", ["web"]),
        new("Laranet.Admin", ["admin"]),
        new("Laranet.Admin.AspNetCore", ["admin-aspnetcore"]),
        new("Laranet.Admin.EntityFrameworkCore", ["admin-efcore"]),
    ];

    /// <summary>
    /// Gets the short names shown in help text and prompts.
    /// </summary>
    public static IReadOnlyList<string> Names { get; } =
        [.. Packages.Select(package => package.Aliases[0])];

    /// <summary>
    /// Gets every referenceable Laranet package identifier, in catalog order.
    /// </summary>
    public static IReadOnlyList<string> All { get; } =
        [.. Packages.Select(package => package.Id)];

    /// <summary>
    /// Resolves one or more selections, each possibly comma-separated.
    /// </summary>
    /// <param name="values">The raw values from the command line.</param>
    /// <returns>The distinct package identifiers, in selection order.</returns>
    /// <exception cref="CliException">A selection is not a known package.</exception>
    public static IReadOnlyList<string> Parse(IEnumerable<string>? values)
    {
        if (values is null)
        {
            return [];
        }

        var resolved = new List<string>();

        foreach (var value in values)
        {
            foreach (var token in value.Split(
                ',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var package = Resolve(token);

                if (!resolved.Contains(package.Id, StringComparer.Ordinal))
                {
                    resolved.Add(package.Id);
                }
            }
        }

        return resolved;
    }

    private static PackageDefinition Resolve(string token)
    {
        foreach (var package in Packages)
        {
            if (string.Equals(package.Id, token, StringComparison.OrdinalIgnoreCase) ||
                package.Aliases.Contains(token, StringComparer.OrdinalIgnoreCase))
            {
                return package;
            }
        }

        throw new CliException(
            $"'{token}' is not a known package. Use {string.Join(", ", Names)} " +
            "or a Laranet package identifier.");
    }
}
