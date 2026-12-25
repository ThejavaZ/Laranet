using System.Text.RegularExpressions;

namespace Laranet.Cli.Commands;

/// <summary>
/// One external command run by a migration operation.
/// </summary>
/// <param name="Arguments">The arguments passed to <c>dotnet</c>.</param>
/// <param name="Environment">Optional environment variables for the process.</param>
internal sealed record MigrationStep(
    string Arguments,
    IReadOnlyDictionary<string, string>? Environment = null);

/// <summary>
/// Builds the sequence of native EF Core commands behind the migration CLI commands.
/// </summary>
internal static partial class MigrationPlanner
{
    [GeneratedRegex(@"Use(Sqlite|SqlServer|Npgsql|MySQL|MySql)\(", RegexOptions.CultureInvariant)]
    private static partial Regex ProviderCall();

    /// <summary>
    /// Gets the EF Core provider used by a generated project.
    /// </summary>
    /// <param name="projectDirectory">The project directory.</param>
    /// <returns>The provider call, such as <c>UseSqlite</c>, or <see langword="null"/>.</returns>
    public static string? DetectProvider(string projectDirectory)
    {
        var configuration = Path.Combine(projectDirectory, "Config", "DatabaseConfig.cs");

        if (!File.Exists(configuration))
        {
            return null;
        }

        var match = ProviderCall().Match(File.ReadAllText(configuration));

        return match.Success ? match.Value[..^1] : null;
    }

    /// <summary>
    /// Checks whether a connection string matches the project's EF Core provider.
    /// </summary>
    /// <param name="provider">The provider call detected in <c>DatabaseConfig.cs</c>.</param>
    /// <param name="connectionString">The resolved connection string.</param>
    /// <returns><see langword="true"/> when they are compatible.</returns>
    public static bool ConnectionStringMatches(string provider, string connectionString)
    {
        var value = connectionString.Trim();

        return provider switch
        {
            "UseSqlite" =>
                (Contains(value, "Data Source=") || Contains(value, "DataSource=")) &&
                !Contains(value, "Server="),
            "UseSqlServer" => Contains(value, "Server="),
            "UseNpgsql" => Contains(value, "Host="),
            "UseMySQL" or "UseMySql" =>
                Contains(value, "Server=") || Contains(value, "Host="),
            _ => true,
        };
    }

    /// <summary>
    /// Gets an example connection string for a provider.
    /// </summary>
    /// <param name="provider">The provider call detected in <c>DatabaseConfig.cs</c>.</param>
    /// <returns>The example, or an empty string for unknown providers.</returns>
    public static string ExpectedConnectionExample(string provider) => provider switch
    {
        "UseSqlite" => "Data Source=Database/<name>.db",
        "UseSqlServer" => "Server=localhost;Database=<name>;Trusted_Connection=True",
        "UseNpgsql" => "Host=localhost;Database=<name>;Username=postgres",
        "UseMySQL" or "UseMySql" => "Server=localhost;Database=<name>;User Id=root",
        _ => string.Empty,
    };

    private static string ContextFolder(string context)
    {
        var typeName = context[(context.LastIndexOf('.') + 1)..];
        var folder = typeName.EndsWith("Context", StringComparison.Ordinal)
            ? typeName[..^"Context".Length]
            : typeName;

        return folder.Length == 0 ? typeName : folder;
    }

    private static bool Contains(string value, string keyword) =>
        value.Contains(keyword, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Builds the steps for adding a migration with the native output directory.
    /// </summary>
    /// <param name="name">The migration name.</param>
    /// <param name="context">The optional fully qualified DbContext type.</param>
    /// <returns>The steps, in execution order.</returns>
    public static IReadOnlyList<MigrationStep> CreateMigration(
        string name,
        string? context = null)
    {
        var outputDirectory = context is null
            ? "Database/Migrations"
            : $"Database/Migrations/{ContextFolder(context)}";
        var arguments = $"ef migrations add {name} --output-dir {outputDirectory}";

        if (context is not null)
        {
            arguments += $" --context \"{context}\"";
        }

        return
        [
            new MigrationStep("restore"),
            new MigrationStep("tool restore"),
            new MigrationStep(arguments),
        ];
    }

    /// <summary>
    /// Builds the steps for a migrate operation.
    /// </summary>
    /// <param name="fresh">Whether to drop the database before applying migrations.</param>
    /// <param name="seed">Whether to run the administrator seeder afterwards.</param>
    /// <param name="supportsSeed">Whether the project handles <c>--laranet-seed</c>.</param>
    /// <param name="context">The optional fully qualified DbContext type.</param>
    /// <returns>The steps, in execution order.</returns>
    /// <exception cref="CliException">Seeding was requested but the project cannot do it.</exception>
    public static IReadOnlyList<MigrationStep> Create(
        bool fresh,
        bool seed,
        bool supportsSeed,
        string? context = null)
    {
        var steps = new List<MigrationStep>
        {
            new("restore"),
            new("tool restore"),
        };

        var contextArgument = context is null
            ? string.Empty
            : $" --context \"{context}\"";

        if (fresh)
        {
            steps.Add(new MigrationStep($"ef database drop --force{contextArgument}"));
        }

        steps.Add(new MigrationStep($"ef database update{contextArgument}"));

        if (seed)
        {
            if (!supportsSeed)
            {
                throw new CliException(
                    "This project does not support --laranet-seed. " +
                    "Regenerate it with 'laranet new <name> --force' to enable seeding.");
            }

            steps.Add(new MigrationStep(
                "run --no-build -- --laranet-seed",
                new Dictionary<string, string>
                {
                    ["Database__SeedOnStartup"] = "false",
                }));
        }

        return steps;
    }
}
