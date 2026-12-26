using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the project creation command.
/// </summary>
internal static class NewCommand
{
    public static Command Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new NewProjectArguments(
            CommandSymbols.Name("The project name, also used as the folder name."),
            CommandSymbols.Output(
                "The directory where the project folder is created. Defaults to the current directory."),
            CommandSymbols.Namespace("The root namespace. Derived from the project name by default."),
            new Option<string?>("--template", "-t")
            {
                Description = "The project template: laranet (default), minimal-api, mvc, layered, hexagonal, modular, or console.",
            },
            new Option<string?>("--layout", "-l")
            {
                Description = "The project layout: project (default) or repository.",
            },
            new Option<string?>("--database", "-d")
            {
                Description =
                    "The database provider: sqlite (default), sqlserver, postgres, mysql, or mariadb.",
            },
            new Option<bool>("--sln")
            {
                Description = "Creates a solution file in the project layout.",
            },
            new Option<string[]>("--with")
            {
                Description =
                    "Laranet packages to reference, comma-separated or repeated: " +
                    $"{string.Join(", ", PackageCatalog.Names)}, or a Laranet package identifier.",
                Arity = ArgumentArity.ZeroOrMore,
            },
            new Option<bool>("--docker")
            {
                Description = "Generates docker-compose.yml (default).",
            },
            new Option<bool>("--no-docker")
            {
                Description = "Skips docker-compose.yml and .env files.",
            },
            new Option<bool>("--git")
            {
                Description = "Initializes a git repository in the new project.",
            },
            new Option<bool>("--no-interaction")
            {
                Description = "Never prompts; uses flags and defaults. Ideal for scripts and CI.",
            },
            CommandSymbols.Force(
                "Writes into an existing non-empty directory and overwrites generated files."),
            CommandSymbols.DryRun(),
            CommandSymbols.Interactive());

        var command = new Command("new", "Creates a new Laranet project.");

        command.Arguments.Add(arguments.Name);
        command.Options.Add(arguments.Output);
        command.Options.Add(arguments.Namespace);
        command.Options.Add(arguments.Template);
        command.Options.Add(arguments.Layout);
        command.Options.Add(arguments.Database);
        command.Options.Add(arguments.Sln);
        command.Options.Add(arguments.With);
        command.Options.Add(arguments.Docker);
        command.Options.Add(arguments.NoDocker);
        command.Options.Add(arguments.Git);
        command.Options.Add(arguments.NoInteraction);
        command.Options.Add(arguments.Force);
        command.Options.Add(arguments.DryRun);
        command.Options.Add(arguments.Interactive);

        command.SetAction(
            parseResult => NewProjectRunner.Run(
                parseResult,
                arguments,
                input,
                output,
                error));

        return command;
    }
}
