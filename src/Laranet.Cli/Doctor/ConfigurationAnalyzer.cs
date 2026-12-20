using System.Text.Json;
using System.Xml.Linq;

namespace Laranet.Cli.Doctor;

/// <summary>
/// Checks the configuration of a generated application without starting it.
/// </summary>
internal static class ConfigurationAnalyzer
{
    /// <summary>
    /// Adds configuration diagnostics when the project uses the generated framework layer.
    /// </summary>
    /// <param name="rootPath">The inspected root directory.</param>
    /// <param name="projects">The discovered projects.</param>
    /// <param name="diagnostics">The report being built.</param>
    public static void Analyze(
        string rootPath,
        IReadOnlyList<DoctorProject> projects,
        List<DoctorDiagnostic> diagnostics)
    {
        var databaseConfig = Directory
            .EnumerateFiles(rootPath, "DatabaseConfig.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildDirectory(path))
            .OrderBy(path => path, StringComparer.Ordinal)
            .FirstOrDefault();

        if (databaseConfig is null)
        {
            return;
        }

        var projectDirectory = Directory.GetParent(Path.GetDirectoryName(databaseConfig)!)?.FullName;

        if (projectDirectory is null)
        {
            return;
        }

        var settingsPath = Path.Combine(projectDirectory, "appsettings.json");

        if (!File.Exists(settingsPath))
        {
            return;
        }

        JsonDocument settings;

        try
        {
            settings = JsonDocument.Parse(File.ReadAllText(settingsPath));
        }
        catch (JsonException)
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET010",
                DoctorSeverity.Error,
                "appsettings.json is not valid JSON.",
                settingsPath));
            return;
        }

        using (settings)
        {
            var project = projects.FirstOrDefault(candidate =>
                string.Equals(
                    Path.GetDirectoryName(candidate.Path),
                    projectDirectory,
                    StringComparison.Ordinal));
            var projectFile = project?.Path
                ?? Directory
                    .EnumerateFiles(projectDirectory, "*.csproj", SearchOption.TopDirectoryOnly)
                    .FirstOrDefault();
            var secretsId = projectFile is null ? null : ReadSecretsId(projectFile);

            CheckConnectionString(settingsPath, settings.RootElement, secretsId, projectDirectory, diagnostics);
            CheckAuthSecret(settingsPath, settings.RootElement, secretsId, diagnostics);
            CheckSeed(settingsPath, settings.RootElement, secretsId, diagnostics);

            if (projectFile is not null)
            {
                CheckUserSecretsId(projectFile, secretsId, diagnostics);
                CheckToolsManifest(projectDirectory, project, settingsPath, diagnostics);
            }
        }
    }

    private static void CheckConnectionString(
        string settingsPath,
        JsonElement root,
        string? secretsId,
        string projectDirectory,
        List<DoctorDiagnostic> diagnostics)
    {
        var connectionString = Resolve(
            Setting(root, "ConnectionStrings", "DefaultConnection"),
            ReadSecret(secretsId, "ConnectionStrings:DefaultConnection"),
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection"));

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET010",
                DoctorSeverity.Error,
                "ConnectionStrings:DefaultConnection is missing. Set it with " +
                "'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"<value>\"'.",
                settingsPath));
            return;
        }

        if (!connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var value = connectionString["Data Source=".Length..].Trim();
        var directory = Path.GetDirectoryName(value);

        if (!string.IsNullOrWhiteSpace(directory) && !Path.IsPathRooted(directory) &&
            !Directory.Exists(Path.Combine(projectDirectory, directory)))
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET015",
                DoctorSeverity.Warning,
                $"SQLite directory '{directory}' does not exist; the database file cannot be created.",
                settingsPath));
        }
    }

    private static void CheckAuthSecret(
        string settingsPath,
        JsonElement root,
        string? secretsId,
        List<DoctorDiagnostic> diagnostics)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("Auth", out var auth) ||
            auth.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var secret = Resolve(
            Setting(root, "Auth", "Secret"),
            ReadSecret(secretsId, "Auth:Secret"),
            Environment.GetEnvironmentVariable("Auth__Secret"));

        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET011",
                DoctorSeverity.Error,
                "Auth:Secret is missing or shorter than 32 characters. Set it with " +
                "'dotnet user-secrets set \"Auth:Secret\" \"<value>\"'.",
                settingsPath));
        }
    }

    private static void CheckSeed(
        string settingsPath,
        JsonElement root,
        string? secretsId,
        List<DoctorDiagnostic> diagnostics)
    {
        var seedOnStartup = bool.TryParse(
            Resolve(
                Setting(root, "Database", "SeedOnStartup"),
                ReadSecret(secretsId, "Database:SeedOnStartup"),
                Environment.GetEnvironmentVariable("Database__SeedOnStartup")),
            out var enabled) && enabled;

        if (!seedOnStartup)
        {
            return;
        }

        var password = Resolve(
            Setting(root, "Seed", "AdminPassword"),
            ReadSecret(secretsId, "Seed:AdminPassword"),
            Environment.GetEnvironmentVariable("Seed__AdminPassword"));

        if (string.IsNullOrWhiteSpace(password))
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET012",
                DoctorSeverity.Error,
                "Seed:AdminPassword is missing while Database:SeedOnStartup is enabled. " +
                "Set it with 'dotnet user-secrets set \"Seed:AdminPassword\" \"<value>\"'.",
                settingsPath));
        }
    }

    private static void CheckUserSecretsId(
        string projectFile,
        string? secretsId,
        List<DoctorDiagnostic> diagnostics)
    {
        if (!string.IsNullOrWhiteSpace(secretsId))
        {
            return;
        }

        diagnostics.Add(new DoctorDiagnostic(
            "LARANET013",
            DoctorSeverity.Warning,
            "The project has no UserSecretsId; run 'dotnet user-secrets init'.",
            projectFile));
    }

    private static void CheckToolsManifest(
        string projectDirectory,
        DoctorProject? project,
        string settingsPath,
        List<DoctorDiagnostic> diagnostics)
    {
        var manifestPath = Path.Combine(projectDirectory, ".config", "dotnet-tools.json");

        if (!File.Exists(manifestPath))
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET014",
                DoctorSeverity.Warning,
                "The pinned dotnet-ef manifest is missing. Run 'dotnet new tool-manifest' " +
                "and 'dotnet tool install dotnet-ef'.",
                settingsPath));
            return;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var tools = document.RootElement.GetProperty("tools");

            if (!tools.TryGetProperty("dotnet-ef", out var tool) ||
                !tool.TryGetProperty("version", out var version))
            {
                return;
            }

            var toolVersion = version.GetString();
            var efVersion = project?.Packages.GetValueOrDefault("Microsoft.EntityFrameworkCore");

            if (!string.IsNullOrWhiteSpace(toolVersion) &&
                !string.IsNullOrWhiteSpace(efVersion) &&
                !string.Equals(toolVersion, efVersion, StringComparison.Ordinal))
            {
                diagnostics.Add(new DoctorDiagnostic(
                    "LARANET014",
                    DoctorSeverity.Warning,
                    $"dotnet-ef {toolVersion} does not match EF Core {efVersion}.",
                    manifestPath));
            }
        }
        catch (JsonException)
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET014",
                DoctorSeverity.Warning,
                "The dotnet-ef manifest is not valid JSON.",
                manifestPath));
        }
    }

    private static string? ReadSecretsId(string projectFile)
    {
        try
        {
            var value = XDocument.Load(projectFile)
                .Descendants()
                .FirstOrDefault(element => element.Name.LocalName == "UserSecretsId")?.Value;

            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
        catch (System.Xml.XmlException)
        {
            return null;
        }
    }

    private static string? ReadSecret(string? secretsId, string key)
    {
        if (string.IsNullOrWhiteSpace(secretsId))
        {
            return null;
        }

        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".microsoft",
            "usersecrets",
            secretsId,
            "secrets.json");

        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty(key, out var value) &&
                value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Setting(JsonElement root, params string[] path)
    {
        var current = root;

        foreach (var segment in path)
        {
            if (current.ValueKind != JsonValueKind.Object ||
                !current.TryGetProperty(segment, out var next))
            {
                return null;
            }

            current = next;
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString(),
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            _ => current.ToString(),
        };
    }

    private static string? Resolve(string? fileValue, string? secretValue, string? environmentValue)
    {
        if (!string.IsNullOrWhiteSpace(environmentValue))
        {
            return environmentValue;
        }

        return !string.IsNullOrWhiteSpace(secretValue) ? secretValue : fileValue;
    }

    private static bool IsBuildDirectory(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
        path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
}
