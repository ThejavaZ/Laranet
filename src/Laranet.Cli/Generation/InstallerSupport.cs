namespace Laranet.Cli.Generation;

/// <summary>
/// Shared, single-responsibility helpers for idempotent <c>install:*</c> commands.
/// </summary>
internal static class InstallerSupport
{
    /// <summary>
    /// Resolves the nearest project and validates that it targets .NET 10.
    /// </summary>
    /// <param name="outputDirectory">The generation output directory.</param>
    /// <returns>The project file, directory, and raw contents.</returns>
    /// <exception cref="CliException">No project was found or it does not target net10.0.</exception>
    public static (string File, string Directory, string Content) RequireNet10Project(
        string outputDirectory)
    {
        var projectFile = Commands.ProjectResolver.Resolve(outputDirectory);
        var projectDirectory = Path.GetDirectoryName(projectFile)!;
        var content = File.ReadAllText(projectFile);

        if (!content.Contains("net10.0", StringComparison.Ordinal))
        {
            throw new CliException(
                $"'{projectFile}' does not target net10.0. " +
                "Install commands require a .NET 10 project.");
        }

        return (projectFile, projectDirectory, content);
    }

    /// <summary>
    /// Ensures every package is referenced once, or previews the additions in dry-run mode.
    /// </summary>
    /// <param name="outputDirectory">The generation output directory.</param>
    /// <param name="packageIds">The package identifiers to ensure.</param>
    /// <param name="version">The version to insert for new references.</param>
    /// <param name="output">The output writer.</param>
    /// <param name="dryRun">Whether to preview without writing.</param>
    public static void EnsurePackages(
        string outputDirectory,
        IEnumerable<string> packageIds,
        string version,
        TextWriter output,
        bool dryRun)
    {
        foreach (var packageId in packageIds)
        {
            if (dryRun)
            {
                if (!PackageInstaller.HasPackage(outputDirectory, packageId))
                {
                    output.WriteLine($"would add      PackageReference {packageId} {version}");
                }

                continue;
            }

            if (PackageInstaller.EnsurePackage(outputDirectory, packageId, version) is { } added)
            {
                output.WriteLine($"added          PackageReference {added} {version}");
            }
        }
    }

    /// <summary>
    /// Writes an installer's additive files through the shared manifest-aware writer.
    /// </summary>
    /// <param name="planName">The generation plan name.</param>
    /// <param name="files">The files to write.</param>
    /// <param name="outputDirectory">The output directory.</param>
    /// <param name="force">Whether to overwrite edited files.</param>
    /// <param name="dryRun">Whether to preview without writing.</param>
    /// <param name="output">The output writer.</param>
    /// <param name="error">The error writer.</param>
    /// <returns>Zero on success; otherwise an error code.</returns>
    public static int WriteFiles(
        string planName,
        IReadOnlyList<GeneratedFile> files,
        string outputDirectory,
        bool force,
        bool dryRun,
        TextWriter output,
        TextWriter error)
    {
        // `laranet new` records its manifest at the directory it was created from,
        // which can be an ancestor of the project. Resolving that root lets an
        // installer regenerate untouched template files instead of reporting them as
        // untracked and demanding --force on a fresh project.
        var displayBaseDirectory = FindManifestRoot(outputDirectory) ?? outputDirectory;

        return new GenerationWriter(output, error, displayBaseDirectory).Write(
            new GenerationPlan(planName, files),
            new GenerationOptions(force, dryRun));
    }

    private static string? FindManifestRoot(string startDirectory)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(startDirectory));

        while (directory is not null)
        {
            if (File.Exists(GenerationManifest.GetPath(directory.FullName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }

}
