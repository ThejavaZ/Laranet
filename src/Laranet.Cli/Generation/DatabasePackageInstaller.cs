namespace Laranet.Cli.Generation;

/// <summary>
/// Ensures the nearest project references the EF Core provider package required by a
/// generated context, without touching any other part of the project file.
/// </summary>
internal static class DatabasePackageInstaller
{
    /// <summary>
    /// Adds the provider package to the nearest <c>.csproj</c> when absent.
    /// </summary>
    /// <param name="outputDirectory">The generator output directory.</param>
    /// <param name="provider">The selected database provider.</param>
    /// <returns>The package identifier that was added, or <see langword="null"/>.</returns>
    public static string? EnsureProvider(string outputDirectory, DatabaseProvider provider)
    {
        var projectFile = FindProjectFile(outputDirectory);

        if (projectFile is null)
        {
            return null;
        }

        var definition = DatabaseProviderCatalog.Resolve(provider);
        var content = File.ReadAllText(projectFile);

        if (content.Contains(
                $"Include=\"{definition.PackageId}\"",
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var reference = $"    <PackageReference Include=\"{definition.PackageId}\" Version=\"{definition.PackageVersion}\" />";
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

        return definition.PackageId;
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
