using System.Text.Json;
using Laranet.Cli.Generation;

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
            var secretsId = AppConfigurationResolver.ReadSecretsId(projectDirectory);

            CheckConnectionString(settingsPath, projectDirectory, diagnostics);
            CheckAuthSecret(settingsPath, settings.RootElement, diagnostics);
            CheckSeed(settingsPath, diagnostics);

            if (projectFile is not null)
            {
                CheckUserSecretsId(projectFile, secretsId, diagnostics);
                CheckToolsManifest(projectDirectory, project, settingsPath, diagnostics);
            }
        }

        CheckFeatureIntegrations(rootPath, projectDirectory, diagnostics);
    }

    private static void CheckFeatureIntegrations(
        string rootPath,
        string projectDirectory,
        List<DoctorDiagnostic> diagnostics)
    {
        var sources = Directory
            .EnumerateFiles(rootPath, "*.cs", SearchOption.AllDirectories)
            .Where(path => !IsBuildDirectory(path))
            .ToArray();
        var allSource = string.Join(
            '\n',
            sources.Select(path => File.ReadAllText(path)));

        if (CountOccurrences(allSource, "AddLaranetPermissions") > 0 &&
            CountOccurrences(allSource, "AddLaranetAdmin") > 0)
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET016",
                DoctorSeverity.Warning,
                "Both Laranet.Permission and Laranet.Admin register an " +
                "IAuthorizationPolicyProvider with add-if-absent semantics. Register " +
                "AddPermissionConfiguration() before AddAdminConfiguration() if permission " +
                "policies should win, or define explicit AuthorizationOptions policies.",
                Path.Combine(projectDirectory, "Program.cs")));
        }

        if (CountOccurrences(allSource, "AddPermissionConfiguration") > 0 &&
            CountOccurrences(allSource, "ApplyLaranetPermissions()") == 0)
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET017",
                DoctorSeverity.Warning,
                "Permissions are registered but no DbContext calls ApplyLaranetPermissions(). " +
                "Re-run 'laranet install:permission' or add it to OnModelCreating.",
                Path.Combine(projectDirectory, "Config", "PermissionConfig.cs")));
        }

        var projectFile = Directory
            .EnumerateFiles(projectDirectory, "*.csproj", SearchOption.TopDirectoryOnly)
            .FirstOrDefault();
        var projectContent = projectFile is null
            ? string.Empty
            : File.ReadAllText(projectFile);

        if (projectContent.Contains("Laranet.Admin.AspNetCore", StringComparison.Ordinal) &&
            CountOccurrences(allSource, "AddLaranetAdmin") == 0)
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET018",
                DoctorSeverity.Warning,
                "Laranet.Admin.AspNetCore is referenced but AddLaranetAdmin(...) was not " +
                "found. Run 'laranet install:admin' or call AddAdminConfiguration(...).",
                Path.Combine(projectDirectory, "Program.cs")));
        }

        if (CountOccurrences(allSource, "AddDbContext<") > 1)
        {
            diagnostics.Add(new DoctorDiagnostic(
                "LARANET019",
                DoctorSeverity.Warning,
                "Multiple DbContext registrations were found. Use 'laranet make:migration' " +
                "and 'laranet migrate' with --context <Type> for each additional context.",
                Path.Combine(projectDirectory, "Config", "DatabaseConfig.cs")));
        }
    }

    private static int CountOccurrences(string content, string token)
    {
        var count = 0;
        var index = 0;

        while ((index = content.IndexOf(token, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += token.Length;
        }

        return count;
    }

    private static void CheckConnectionString(
        string settingsPath,
        string projectDirectory,
        List<DoctorDiagnostic> diagnostics)
    {
        var connectionString = AppConfigurationResolver.Get(
            projectDirectory,
            "ConnectionStrings:DefaultConnection",
            "ConnectionStrings__DefaultConnection");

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
        List<DoctorDiagnostic> diagnostics)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("Auth", out var auth) ||
            auth.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var secret = AppConfigurationResolver.Get(
            Path.GetDirectoryName(settingsPath)!,
            "Auth:Secret",
            "Auth__Secret");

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
        List<DoctorDiagnostic> diagnostics)
    {
        var projectDirectory = Path.GetDirectoryName(settingsPath)!;
        var seedOnStartup = bool.TryParse(
            AppConfigurationResolver.Get(
                projectDirectory,
                "Database:SeedOnStartup",
                "Database__SeedOnStartup"),
            out var enabled) && enabled;

        if (!seedOnStartup)
        {
            return;
        }

        var password = AppConfigurationResolver.Get(
            projectDirectory,
            "Seed:AdminPassword",
            "Seed__AdminPassword");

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

    private static bool IsBuildDirectory(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
        path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
}
