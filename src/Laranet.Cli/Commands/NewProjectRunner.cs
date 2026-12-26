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
        var noInteraction = parseResult.GetValue(arguments.NoInteraction);
        var forceInteractive = parseResult.GetValue(arguments.Interactive);
        var interactive = !noInteraction &&
            (forceInteractive || (!Console.IsInputRedirected && !Console.IsOutputRedirected));

        if (parseResult.GetValue(arguments.Docker) && parseResult.GetValue(arguments.NoDocker))
        {
            throw new CliException("Use either --docker or --no-docker, not both.");
        }

        var interaction = interactive ? new ConsoleInteraction(input, output) : null;

        if (interactive)
        {
            CliStyle.WriteBanner(output);
        }

        var rawName = parseResult.GetValue(arguments.Name);
        var projectName = interaction is not null && string.IsNullOrWhiteSpace(rawName)
            ? interaction.AskUntil("Project name: ", ProjectName.Folder)
            : ProjectName.Folder(rawName ?? string.Empty);

        var templateValue = parseResult.GetValue(arguments.Template);
        var template = interaction is not null && string.IsNullOrWhiteSpace(templateValue)
            ? NewProjectWizard.AskTemplate(interaction)
            : ProjectTemplates.Parse(templateValue);

        var layoutValue = parseResult.GetValue(arguments.Layout);
        var layout = interaction is not null && string.IsNullOrWhiteSpace(layoutValue)
            ? interaction.AskLayout()
            : ProjectLayoutParser.Parse(layoutValue);

        var definition = ProjectTemplateCatalog.Resolve(template);
        var databaseValue = parseResult.GetValue(arguments.Database);
        var database = interaction is not null
                && string.IsNullOrWhiteSpace(databaseValue)
                && definition.UsesDatabase
            ? NewProjectWizard.AskDatabase(interaction)
            : DatabaseProviderCatalog.Parse(databaseValue);

        var withValues = parseResult.GetValue(arguments.With);
        IReadOnlyList<string> packages = withValues is { Length: > 0 }
            ? PackageCatalog.Parse(withValues)
            : interaction is not null && template == ProjectTemplate.Laranet
                ? NewProjectWizard.AskPackages(interaction)
                : [];

        var includeDockerCompose = template == ProjectTemplate.Laranet &&
            ResolveDocker(parseResult, arguments, interaction);
        var initGit = template == ProjectTemplate.Laranet &&
            ResolveGit(parseResult, arguments, interaction);

        var outputRoot = Path.GetFullPath(parseResult.GetValue(arguments.Output) ?? ".");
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

        if (interaction is not null)
        {
            NewProjectWizard.PrintSummary(
                output,
                projectName,
                template,
                layout,
                database,
                packages,
                includeDockerCompose,
                initGit);

            if (!interaction.ConfirmDefaultYes("Create this project? [Y/n] "))
            {
                error.WriteLine("error: cancelled.");

                return 1;
            }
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
                    database,
                    includeDockerCompose)));

        var plan = GeneratorRegistry.Create(GeneratorKind.Project, context);

        if (interactive)
        {
            CliStyle.WriteHeader(output, $"Creating {projectName}...");
            output.WriteLine();
        }

        var exitCode = new GenerationWriter(output, error, outputRoot, interaction).Write(
            plan,
            new GenerationOptions(force, dryRun));

        if (exitCode != 0)
        {
            return exitCode;
        }

        if (initGit && !dryRun)
        {
            NewProjectWizard.InitGit(projectDirectory, output, error);
        }

        NewProjectWizard.PrintNextSteps(
            output,
            projectDirectory,
            projectName,
            template,
            layout,
            dryRun);

        return 0;
    }

    private static bool ResolveDocker(
        ParseResult parseResult,
        NewProjectArguments arguments,
        ConsoleInteraction? interaction)
    {
        if (parseResult.GetValue(arguments.NoDocker))
        {
            return false;
        }

        if (parseResult.GetValue(arguments.Docker))
        {
            return true;
        }

        return interaction is null
            || interaction.ConfirmDefaultYes("Generate docker-compose.yml? [Y/n] ");
    }

    private static bool ResolveGit(
        ParseResult parseResult,
        NewProjectArguments arguments,
        ConsoleInteraction? interaction)
    {
        if (parseResult.GetValue(arguments.Git))
        {
            return true;
        }

        return interaction is not null
            && interaction.Confirm("Initialize a git repository? [y/N] ");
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
    Option<bool> Docker,
    Option<bool> NoDocker,
    Option<bool> Git,
    Option<bool> NoInteraction,
    Option<bool> Force,
    Option<bool> DryRun,
    Option<bool> Interactive);
