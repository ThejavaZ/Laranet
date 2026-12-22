namespace Laranet.Cli.Generation;

/// <summary>
/// Detects projects scaffolded by the <c>laranet</c> template.
/// </summary>
internal static class LaranetProjectDetector
{
    /// <summary>
    /// Checks whether a directory contains the generated framework layer.
    /// </summary>
    /// <param name="outputDirectory">The generation output directory.</param>
    /// <returns><see langword="true"/> when generators should use the application layout.</returns>
    public static bool IsLaranetProject(string outputDirectory)
    {
        return File.Exists(Path.Combine(outputDirectory, "Config", "DatabaseConfig.cs"))
            && Directory.Exists(Path.Combine(outputDirectory, "App"))
            && Directory
                .EnumerateFiles(outputDirectory, "*.csproj", SearchOption.TopDirectoryOnly)
                .Any();
    }
}
