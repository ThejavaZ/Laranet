using System.Text.Json;

namespace Laranet.Cli.Generation;

/// <summary>
/// Idempotent, formatting-preserving patches for an application's configuration files.
/// Shared by <c>install:*</c> commands so each installer owns only its own settings.
/// </summary>
internal static class InstallerConfigPatchers
{
    /// <summary>
    /// Adds a top-level JSON section with default values when the section is absent.
    /// Existing user values are never overwritten.
    /// </summary>
    /// <param name="projectDirectory">The directory containing <c>appsettings.json</c>.</param>
    /// <param name="sectionName">The top-level section name.</param>
    /// <param name="defaults">Default key/value pairs for the section.</param>
    /// <param name="dryRun">Whether to preview without writing.</param>
    /// <param name="output">The output writer.</param>
    /// <returns><see langword="true"/> when a patch was applied or previewed.</returns>
    public static bool PatchAppSettings(
        string projectDirectory,
        string sectionName,
        IReadOnlyList<(string Key, string Value)> defaults,
        bool dryRun,
        TextWriter output)
    {
        var settingsPath = Path.Combine(projectDirectory, "appsettings.json");

        if (!File.Exists(settingsPath))
        {
            return false;
        }

        var content = File.ReadAllText(settingsPath);

        using (var document = JsonDocument.Parse(content))
        {
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty(sectionName, out _))
            {
                return false;
            }
        }

        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var closeBrace = content.LastIndexOf('}');

        if (closeBrace < 0)
        {
            return false;
        }

        var beforeBrace = content[..closeBrace].TrimEnd();
        var needsComma = !beforeBrace.EndsWith('{') && !beforeBrace.EndsWith(',');
        var lines = defaults.Select((pair, index) =>
            $"    \"{pair.Key}\": \"{pair.Value.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"" +
            (index == defaults.Count - 1 ? string.Empty : ","));
        var section = (needsComma ? "," : string.Empty) + eol +
            $"  \"{sectionName}\": {{{eol}" +
            string.Join(eol, lines) + eol +
            "  }";

        var updated = content[..beforeBrace.Length] + section +
            eol + content[closeBrace..];

        if (!dryRun)
        {
            File.WriteAllText(settingsPath, updated);
        }

        output.WriteLine($"{(dryRun ? "would patch" : "patched     ")} appsettings.json: {sectionName} section");

        return true;
    }

    /// <summary>
    /// Adds an environment entry to the <c>app</c> service of <c>docker-compose.yml</c>
    /// when the key is absent, preserving the rest of the file.
    /// </summary>
    /// <param name="composePath">The path to <c>docker-compose.yml</c>.</param>
    /// <param name="key">The environment variable name.</param>
    /// <param name="value">The environment variable value.</param>
    /// <param name="dryRun">Whether to preview without writing.</param>
    /// <param name="output">The output writer.</param>
    /// <returns><see langword="true"/> when a patch was applied or previewed.</returns>
    public static bool PatchComposeAppEnvironment(
        string? composePath,
        string key,
        string value,
        bool dryRun,
        TextWriter output)
    {
        if (composePath is null || !File.Exists(composePath))
        {
            return false;
        }

        var content = File.ReadAllText(composePath);
        var eol = content.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var lines = content.Split(eol);

        var appIndex = Array.FindIndex(lines, line => line == "  app:");

        if (appIndex < 0)
        {
            return false;
        }

        var envIndex = -1;

        for (var index = appIndex + 1; index < lines.Length; index++)
        {
            if (lines[index] == "    environment:")
            {
                envIndex = index;
                break;
            }

            if (lines[index].StartsWith("  ", StringComparison.Ordinal) &&
                !lines[index].StartsWith("   ", StringComparison.Ordinal))
            {
                break;
            }
        }

        if (envIndex < 0)
        {
            return false;
        }

        var insertAt = envIndex + 1;

        while (insertAt < lines.Length &&
               lines[insertAt].StartsWith("      ", StringComparison.Ordinal))
        {
            if (lines[insertAt].Contains(key + ":", StringComparison.Ordinal))
            {
                return false;
            }

            insertAt++;
        }

        var updated = new List<string>(lines);
        updated.Insert(insertAt, $"      {key}: {value}");

        if (!dryRun)
        {
            File.WriteAllText(composePath, string.Join(eol, updated));
        }

        output.WriteLine($"{(dryRun ? "would patch" : "patched     ")} docker-compose.yml: {key}={value}");

        return true;
    }

    /// <summary>
    /// Finds <c>docker-compose.yml</c> in the project directory or its nearest ancestors.
    /// </summary>
    /// <param name="startDirectory">The directory to start searching from.</param>
    /// <returns>The absolute path, or <see langword="null"/>.</returns>
    public static string? FindComposeFile(string startDirectory)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(startDirectory));

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "docker-compose.yml");

            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }
}
