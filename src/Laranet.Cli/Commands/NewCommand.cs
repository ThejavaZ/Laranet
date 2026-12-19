using System.CommandLine;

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
                Description = "The project template: minimal-api (default), mvc, layered, hexagonal, modular, or console.",
            },
            new Option<string?>("--layout", "-l")
            {
                Description = "The project layout: project (default) or repository.",
            },
            new Option<bool>("--sln")
            {
                Description = "Creates a solution file in the project layout.",
            },
            new Option<bool>("--with-data")
            {
                Description = "References the Laranet.Data package.",
            },
            new Option<bool>("--with-efcore")
            {
                Description = "References the Laranet.EntityFrameworkCore package.",
            },
            new Option<bool>("--with-aspnetcore")
            {
                Description = "References the Laranet.AspNetCore package.",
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
        command.Options.Add(arguments.Sln);
        command.Options.Add(arguments.WithData);
        command.Options.Add(arguments.WithEfCore);
        command.Options.Add(arguments.WithAspNetCore);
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
