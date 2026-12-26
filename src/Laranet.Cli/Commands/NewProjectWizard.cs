using System.Diagnostics;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Interactive flow and presentation for <c>laranet new</c>.
/// </summary>
internal static class NewProjectWizard
{
    private static readonly IReadOnlyList<Choice> TemplateChoices =
    [
        new("laranet", "laranet", "Recommended: full architecture, Identity, EF Core, Razor components, Docker"),
        new("minimal-api", "minimal-api", "Minimal endpoints, fastest starting point"),
        new("mvc", "mvc", "Controllers and Razor views"),
        new("layered", "layered", "Domain, application, infrastructure, and web projects"),
        new("hexagonal", "hexagonal", "Same layers with ports and adapters"),
        new("modular", "modular", "Feature folders for vertical slices"),
        new("console", "console", "Executable without ASP.NET Core"),
    ];

    private static readonly IReadOnlyList<Choice> DatabaseChoices =
    [
        new("sqlite", "sqlite", "Recommended: local file, no server required"),
        new("sqlserver", "sqlserver", "Microsoft SQL Server"),
        new("postgres", "postgres", "PostgreSQL"),
        new("mysql", "mysql", "MySQL"),
        new("mariadb", "mariadb", "MariaDB"),
    ];

    public static ProjectTemplate AskTemplate(ConsoleInteraction interaction) =>
        interaction.AskChoice<ProjectTemplate>(
            "Select a template:",
            TemplateChoices,
            "laranet",
            $"Template [{string.Join('/', ProjectTemplates.Names)}] (laranet): ",
            ProjectTemplates.Parse);

    public static DatabaseProvider AskDatabase(ConsoleInteraction interaction) =>
        interaction.AskChoice<DatabaseProvider>(
            "Select a database provider:",
            DatabaseChoices,
            "sqlite",
            $"Database [{string.Join('/', DatabaseProviderCatalog.Names)}] (sqlite): ",
            DatabaseProviderCatalog.Parse);

    public static IReadOnlyList<string> AskPackages(ConsoleInteraction interaction)
    {
        interaction.AskChoiceNote(
            "Optional packages. Admin packages are experimental and off by default.");

        return interaction.AskPackages();
    }

    public static void PrintSummary(
        TextWriter output,
        string projectName,
        ProjectTemplate template,
        ProjectLayout layout,
        DatabaseProvider database,
        IReadOnlyList<string> packages,
        bool includeDockerCompose,
        bool initGit)
    {
        CliStyle.WriteHeader(output, "Summary:");
        output.WriteLine($"  Project:   {projectName}");
        output.WriteLine($"  Template:  {ProjectTemplateCatalog.Resolve(template).Name}");
        output.WriteLine($"  Layout:    {layout.ToString().ToLowerInvariant()}");

        if (ProjectTemplateCatalog.Resolve(template).UsesDatabase)
        {
            output.WriteLine($"  Database:  {DatabaseProviderCatalog.Resolve(database).Name}");
        }

        output.WriteLine(
            $"  Auth:      {(template == ProjectTemplate.Laranet ? "ASP.NET Core Identity + JWT" : "none")}");
        output.WriteLine(
            $"  Packages:  {(packages.Count == 0 ? "none" : string.Join(", ", packages))}");
        output.WriteLine(
            $"  Compose:   {(includeDockerCompose ? "yes" : "no")}");
        output.WriteLine($"  Git init:  {(initGit ? "yes" : "no")}");
        output.WriteLine();
    }

    public static void PrintNextSteps(
        TextWriter output,
        string projectDirectory,
        string projectName,
        ProjectTemplate template,
        ProjectLayout layout,
        bool dryRun)
    {
        if (dryRun)
        {
            return;
        }

        var hostPath = ProjectTemplates.HostProjectPath(template, projectName);
        var runCommand = hostPath is not null
            ? $"dotnet run --project {hostPath}"
            : layout == ProjectLayout.Repository
                ? $"dotnet run --project src/{projectName}/{projectName}.csproj"
                : "dotnet run";

        output.WriteLine();
        CliStyle.WriteHeader(output, "Next steps:");
        output.WriteLine($"  cd \"{projectDirectory}\"");
        output.WriteLine($"  {runCommand}");

        if (template is ProjectTemplate.Laranet or ProjectTemplate.Mvc)
        {
            output.WriteLine("  URL:       http://localhost:5080");
        }

        if (ProjectTemplateCatalog.Resolve(template).UsesDatabase)
        {
            output.WriteLine("  dotnet tool restore");
            output.WriteLine("  dotnet ef database update");
        }
    }

    public static void InitGit(string projectDirectory, TextWriter output, TextWriter error)
    {
        if (Directory.Exists(Path.Combine(projectDirectory, ".git")))
        {
            return;
        }

        try
        {
            var startInfo = new ProcessStartInfo("git", "init")
            {
                WorkingDirectory = projectDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };

            using var process = Process.Start(startInfo);

            if (process is null)
            {
                CliStyle.WriteWarning(output, "Could not run 'git init'; initialize the repository manually.");
                return;
            }

            process.WaitForExit();

            if (process.ExitCode == 0)
            {
                output.WriteLine("initialized  git repository");
            }
            else
            {
                CliStyle.WriteWarning(output, "'git init' failed; initialize the repository manually.");
            }
        }
        catch (Exception exception) when (exception is IOException or System.ComponentModel.Win32Exception)
        {
            CliStyle.WriteWarning(error, "'git init' is unavailable; initialize the repository manually.");
        }
    }
}
