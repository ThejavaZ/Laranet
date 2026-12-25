namespace Laranet.Cli.Generation;

/// <summary>
/// Describes the database conventions and EF packages of the target project.
/// </summary>
/// <param name="UsesLaranetConventions">
/// Whether the project references <c>Laranet.EntityFrameworkCore</c>.
/// </param>
/// <param name="UsesPomeloMySql">
/// Whether MySQL should use Pomelo's <c>UseMySql</c> instead of
/// <c>MySql.EntityFrameworkCore</c>'s <c>UseMySQL</c>.
/// </param>
/// <param name="ModelsNamespace">The namespace where entity classes live.</param>
internal sealed record DatabaseProjectProfile(
    bool UsesLaranetConventions,
    bool UsesPomeloMySql,
    string ModelsNamespace)
{
    /// <summary>
    /// Detects the database profile from the nearest <c>.csproj</c> and layout.
    /// </summary>
    /// <param name="outputDirectory">The generator output directory.</param>
    /// <param name="baseNamespace">The base namespace of the project.</param>
    /// <returns>The detected profile.</returns>
    public static DatabaseProjectProfile Detect(
        string outputDirectory,
        string baseNamespace)
    {
        var projectFile = FindProjectFile(outputDirectory);
        var content = projectFile is null
            ? string.Empty
            : File.ReadAllText(projectFile);

        var referencesMySqlProvider =
            content.Contains("MySql.EntityFrameworkCore", StringComparison.Ordinal);

        return new DatabaseProjectProfile(
            content.Contains("Laranet.EntityFrameworkCore", StringComparison.Ordinal),
            !referencesMySqlProvider,
            LaranetProjectDetector.IsLaranetProject(outputDirectory)
                ? $"{baseNamespace}.App.Models"
                : $"{baseNamespace}.Models");
    }

    private static string? FindProjectFile(string outputDirectory)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(outputDirectory));

        while (directory is not null)
        {
            var project = directory
                .EnumerateFiles("*.csproj", SearchOption.TopDirectoryOnly)
                .FirstOrDefault();

            if (project is not null)
            {
                return project.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
