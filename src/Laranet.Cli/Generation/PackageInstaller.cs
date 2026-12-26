namespace Laranet.Cli.Generation;

/// <summary>
/// Adds <c>PackageReference</c> entries to the nearest <c>.csproj</c> idempotently,
/// without rewriting the rest of the project file.
/// </summary>
internal static class PackageInstaller
{
    /// <summary>
    /// Ensures the EF Core provider package for <paramref name="provider"/> is referenced.
    /// </summary>
    /// <param name="outputDirectory">The generator output directory.</param>
    /// <param name="provider">The selected database provider.</param>
    /// <returns>The package identifier that was added, or <see langword="null"/>.</returns>
    public static string? EnsureProvider(string outputDirectory, DatabaseProvider provider)
    {
        var definition = DatabaseProviderCatalog.Resolve(provider);

        return EnsurePackage(
            outputDirectory,
            definition.PackageId,
            definition.PackageVersion);
    }

    /// <summary>
    /// Ensures <paramref name="packageId"/> is referenced by the nearest project.
    /// </summary>
    /// <param name="outputDirectory">The generator output directory.</param>
    /// <param name="packageId">The NuGet package identifier.</param>
    /// <param name="version">The package version; defaults to <see cref="LaranetVersion.Current"/>.</param>
    /// <returns>The package identifier that was added, or <see langword="null"/>.</returns>
    public static string? EnsurePackage(
        string outputDirectory,
        string packageId,
        string? version = null)
    {
        var projectFile = FindProjectFile(outputDirectory);

        if (projectFile is null)
        {
            return null;
        }

        var content = File.ReadAllText(projectFile);

        if (HasReference(content, packageId))
        {
            return null;
        }

        var resolvedVersion = version ?? LaranetVersion.Current;
        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var reference =
            $"    <PackageReference Include=\"{packageId}\" Version=\"{resolvedVersion}\" />";
        var itemGroupEnd = content.LastIndexOf("</ItemGroup>", StringComparison.Ordinal);

        string updated;
        if (itemGroupEnd >= 0)
        {
            updated = content.Insert(itemGroupEnd, reference + eol);
        }
        else
        {
            var projectEnd = content.LastIndexOf("</Project>", StringComparison.Ordinal);

            if (projectEnd < 0)
            {
                return null;
            }

            updated = content.Insert(
                projectEnd,
                $"  <ItemGroup>{eol}{reference}{eol}  </ItemGroup>{eol}");
        }

        File.WriteAllText(projectFile, updated);

        return packageId;
    }

    /// <summary>
    /// Checks whether the nearest project already references <paramref name="packageId"/>.
    /// </summary>
    /// <param name="outputDirectory">The generator output directory.</param>
    /// <param name="packageId">The NuGet package identifier.</param>
    /// <returns><see langword="true"/> when the reference is present.</returns>
    public static bool HasPackage(string outputDirectory, string packageId)
    {
        var projectFile = FindProjectFile(outputDirectory);

        return projectFile is not null && HasReference(File.ReadAllText(projectFile), packageId);
    }

    /// <summary>
    /// Finds the nearest <c>.csproj</c>, walking up from <paramref name="outputDirectory"/>.
    /// </summary>
    /// <param name="outputDirectory">The directory to start from.</param>
    /// <returns>The absolute project path, or <see langword="null"/>.</returns>
    public static string? FindProjectFile(string outputDirectory)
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

    private static bool HasReference(string content, string packageId) =>
        content.Contains($"Include=\"{packageId}\"", StringComparison.OrdinalIgnoreCase);
}
