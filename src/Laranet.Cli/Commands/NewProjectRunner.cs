using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes the project creation command from parsed command-line input.
/// </summary>
internal static class NewProjectRunner
{
    public static int Run(
        ParseResult parseResult,
        NewProjectArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        return CliGuard.Run(
            () => Execute(parseResult, arguments, input, output, error),
            error);
    }

    private static int Execute(
        ParseResult parseResult,
        NewProjectArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        var interaction = parseResult.GetValue(arguments.Interactive)
                ? new ConsoleInteraction(input, output)
                : null;

        var rawName = parseResult.GetValue(arguments.Name);
        var projectName = interaction is not null && string.IsNullOrWhiteSpace(rawName)
            ? interaction.AskUntil("Project name: ", ProjectName.Folder)
            : ProjectName.Folder(rawName ?? string.Empty);

        var templateValue = parseResult.GetValue(arguments.Template);
        var template = interaction is not null && string.IsNullOrWhiteSpace(templateValue)
            ? interaction.AskTemplate()
            : ProjectTemplates.Parse(templateValue);

        var layoutValue = parseResult.GetValue(arguments.Layout);
        var layout = interaction is not null && string.IsNullOrWhiteSpace(layoutValue)
            ? interaction.AskLayout()
            : ProjectLayoutParser.Parse(layoutValue);

        var databaseValue = parseResult.GetValue(arguments.Database);
        var database = DatabaseProviderCatalog.Parse(databaseValue);

        if (interaction is not null
            && string.IsNullOrWhiteSpace(databaseValue)
            && ProjectTemplateCatalog.Resolve(template).UsesDatabase)
        {
            database = interaction.AskDatabase();
        }

        IReadOnlyList<string> packages = PackageCatalog.Parse(
            parseResult.GetValue(arguments.With));

        if (interaction is not null && packages.Count == 0)
        {
            packages = interaction.AskPackages();
        }

        var outputRoot = Path.GetFullPath(
            parseResult.GetValue(arguments.Output) ?? ".");
        var projectDirectory = Path.Combine(outputRoot, projectName);
        var force = parseResult.GetValue(arguments.Force);
        var dryRun = parseResult.GetValue(arguments.DryRun);

        if (!force
            && Directory.Exists(projectDirectory)
            && Directory.EnumerateFileSystemEntries(projectDirectory).Any())
        {
            if (interaction is null)
            {
                error.WriteLine(
                    $"error: {projectName} already exists and is not empty. Use --force to write into it anyway.");

                return 1;
            }

            if (!interaction.Confirm(
                $"{projectName} already exists and is not empty. Write into it anyway? [y/N] "))
            {
                error.WriteLine("error: cancelled.");

                return 1;
            }

            force = true;
        }

        var explicitNamespace = parseResult.GetValue(arguments.Namespace);
        var rootNamespace = string.IsNullOrWhiteSpace(explicitNamespace)
            ? ProjectName.Namespace(projectName)
            : explicitNamespace.Trim();

        NamespaceResolver.Validate(rootNamespace);

        var context = new GenerationContext(
            projectName,
            rootNamespace,
            outputRoot,
            Flat: false,
            TemplateCatalog.Discover(outputRoot),
            new GenerationSettings(
                Project: new ProjectGenerationSettings(
                    template,
                    layout,
                    parseResult.GetValue(arguments.Sln),
                    packages,
                    database)));

        var plan = GeneratorRegistry.Create(GeneratorKind.Project, context);

        var exitCode = new GenerationWriter(output, error, outputRoot, interaction).Write(
            plan,
            new GenerationOptions(force, dryRun));

        if (exitCode == 0 && !dryRun)
        {
            output.WriteLine();
            output.WriteLine("Next steps:");
            output.WriteLine($"  cd \"{projectDirectory}\"");

            var hostProjectPath = ProjectTemplates.HostProjectPath(
                template,
                projectName);

            if (hostProjectPath is not null)
            {
                output.WriteLine($"  dotnet run --project {hostProjectPath}");
            }
            else if (layout == ProjectLayout.Repository)
            {
                output.WriteLine(
                    $"  dotnet run --project src/{projectName}/{projectName}.csproj");
            }
            else
            {
                output.WriteLine("  dotnet run");
            }
        }

        return exitCode;
    }
}

/// <summary>
/// Holds the command-line symbols used by the project creation command.
/// </summary>
internal sealed record NewProjectArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
    Option<string?> Template,
    Option<string?> Layout,
    Option<string?> Database,
    Option<bool> Sln,
    Option<string[]> With,
    Option<bool> Force,
    Option<bool> DryRun,
    Option<bool> Interactive);
