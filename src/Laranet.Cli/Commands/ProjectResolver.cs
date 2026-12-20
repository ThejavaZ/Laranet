namespace Laranet.Cli.Commands;

/// <summary>
/// Resolves the project file to inspect from a directory or a project file path.
/// </summary>
internal static class ProjectResolver
{
    /// <summary>
    /// Resolves the project file.
    /// </summary>
    /// <param name="target">A directory, a project file, or a path to either.</param>
    /// <returns>The absolute project file path.</returns>
    /// <exception cref="CliException">No project could be found.</exception>
    public static string Resolve(string target)
    {
        var path = Path.GetFullPath(target);

        if (File.Exists(path) &&
            string.Equals(Path.GetExtension(path), ".csproj", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }

        if (Directory.Exists(path))
        {
            var project = Directory
                .GetFiles(path, "*.csproj", SearchOption.TopDirectoryOnly)
                .OrderBy(candidate => candidate, StringComparer.Ordinal)
                .FirstOrDefault();

            if (project is not null)
            {
                return project;
            }

            var sourceDirectory = Path.Combine(path, "src");

            if (Directory.Exists(sourceDirectory))
            {
                project = Directory
                    .GetFiles(sourceDirectory, "*.csproj", SearchOption.AllDirectories)
                    .OrderBy(candidate => candidate, StringComparer.Ordinal)
                    .FirstOrDefault();

                if (project is not null)
                {
                    return project;
                }
            }
        }

        throw new CliException(
            $"No project found in '{path}'. Pass --path with a project directory.");
    }
}
