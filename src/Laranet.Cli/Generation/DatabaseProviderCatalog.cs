namespace Laranet.Cli.Generation;

/// <summary>
/// Describes a database provider supported by a generated project.
/// </summary>
/// <param name="Provider">The provider identifier.</param>
/// <param name="Name">The canonical CLI name.</param>
/// <param name="Aliases">Alternative CLI names.</param>
/// <param name="PackageId">The EF Core provider package.</param>
/// <param name="PackageVersion">The pinned provider package version.</param>
/// <param name="UseCall">The provider registration call, without the options receiver.</param>
/// <param name="MigrationVariant">The template folder holding this provider's migrations.</param>
/// <param name="FilteredIndexFilter">
/// The C#-escaped SQL filter for soft-deleted unique indexes, or an empty string when
/// the provider uses generated active columns instead.
/// </param>
/// <param name="UsesComputedActiveColumns">
/// Whether the provider lacks partial indexes and needs generated columns.
/// </param>
/// <param name="EnsuresDatabaseDirectory">
/// Whether the provider creates a local file and therefore needs its directory to exist.
/// </param>
internal sealed record DatabaseProviderDefinition(
    DatabaseProvider Provider,
    string Name,
    IReadOnlyList<string> Aliases,
    string PackageId,
    string PackageVersion,
    string UseCall,
    string MigrationVariant,
    string FilteredIndexFilter,
    bool UsesComputedActiveColumns,
    bool EnsuresDatabaseDirectory);

/// <summary>
/// Resolves and describes the database providers available to generated projects.
/// </summary>
internal static class DatabaseProviderCatalog
{
    private static readonly IReadOnlyList<DatabaseProviderDefinition> Providers =
    [
        new(
            DatabaseProvider.Sqlite,
            "sqlite",
            [],
            "Microsoft.EntityFrameworkCore.Sqlite",
            "10.0.16",
            "UseSqlite(connectionString)",
            "sqlite",
            "\\\"IsDeleted\\\" = 0",
            UsesComputedActiveColumns: false,
            EnsuresDatabaseDirectory: true),
        new(
            DatabaseProvider.SqlServer,
            "sqlserver",
            ["mssql"],
            "Microsoft.EntityFrameworkCore.SqlServer",
            "10.0.16",
            "UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure())",
            "sqlserver",
            "[IsDeleted] = 0",
            UsesComputedActiveColumns: false,
            EnsuresDatabaseDirectory: false),
        new(
            DatabaseProvider.Postgres,
            "postgres",
            ["postgresql", "psql"],
            "Npgsql.EntityFrameworkCore.PostgreSQL",
            "10.0.3",
            "UseNpgsql(connectionString)",
            "postgres",
            "\\\"IsDeleted\\\" = false",
            UsesComputedActiveColumns: false,
            EnsuresDatabaseDirectory: false),
        new(
            DatabaseProvider.MySql,
            "mysql",
            [],
            "MySql.EntityFrameworkCore",
            "10.0.12",
            "UseMySQL(connectionString)",
            "mysql",
            string.Empty,
            UsesComputedActiveColumns: true,
            EnsuresDatabaseDirectory: false),
        new(
            DatabaseProvider.MariaDb,
            "mariadb",
            ["maria"],
            "MySql.EntityFrameworkCore",
            "10.0.12",
            "UseMySQL(connectionString)",
            "mysql",
            string.Empty,
            UsesComputedActiveColumns: true,
            EnsuresDatabaseDirectory: false),
    ];

    /// <summary>
    /// Gets the canonical provider names shown in help text and prompts.
    /// </summary>
    public static IReadOnlyList<string> Names { get; } =
        [.. Providers.Select(provider => provider.Name)];

    /// <summary>
    /// Resolves a description of the selected provider.
    /// </summary>
    /// <param name="provider">The provider identifier.</param>
    /// <returns>The provider definition.</returns>
    public static DatabaseProviderDefinition Resolve(DatabaseProvider provider)
    {
        return Providers.FirstOrDefault(candidate => candidate.Provider == provider)
            ?? throw new ArgumentOutOfRangeException(nameof(provider), provider, null);
    }

    /// <summary>
    /// Parses a provider name supplied on the command line.
    /// </summary>
    /// <param name="value">The name or alias, or <see langword="null"/> for SQLite.</param>
    /// <returns>The parsed provider.</returns>
    /// <exception cref="CliException">The provider name is not known.</exception>
    public static DatabaseProvider Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return DatabaseProvider.Sqlite;
        }

        var requested = value.Trim().ToLowerInvariant();

        foreach (var provider in Providers)
        {
            if (string.Equals(provider.Name, requested, StringComparison.Ordinal) ||
                provider.Aliases.Contains(requested, StringComparer.Ordinal))
            {
                return provider.Provider;
            }
        }

        throw new CliException(
            $"'{value}' is not a known database provider. Use {string.Join(", ", Names)}.");
    }

    /// <summary>
    /// Gets the default connection string written to <c>appsettings.json</c>.
    /// </summary>
    /// <param name="provider">The provider identifier.</param>
    /// <param name="projectName">The project folder name.</param>
    /// <returns>The connection string value.</returns>
    public static string DefaultConnectionString(
        DatabaseProvider provider,
        string projectName)
    {
        return provider == DatabaseProvider.Sqlite
            ? $"Data Source=Database/{projectName}.db"
            : string.Empty;
    }

    /// <summary>
    /// Gets an example connection string documented in the generated README.
    /// </summary>
    /// <param name="provider">The provider identifier.</param>
    /// <param name="projectName">The project folder name.</param>
    /// <returns>The example connection string.</returns>
    public static string ConnectionExample(
        DatabaseProvider provider,
        string projectName)
    {
        return Resolve(provider).Provider switch
        {
            DatabaseProvider.Sqlite => $"Data Source=Database/{projectName}.db",
            DatabaseProvider.SqlServer =>
                $"Server=localhost;Database={projectName};Trusted_Connection=True;TrustServerCertificate=True",
            DatabaseProvider.Postgres =>
                $"Host=localhost;Database={projectName};Username=postgres;Password=<password>",
            DatabaseProvider.MySql or DatabaseProvider.MariaDb =>
                $"Server=localhost;Database={projectName};User Id=root;Password=<password>",
            _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null),
        };
    }
}
