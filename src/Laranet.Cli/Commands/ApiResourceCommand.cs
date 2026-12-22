using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the API resource generation command.
/// </summary>
internal static class ApiResourceCommand
{
    public static Command Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new ApiResourceArguments(
            CommandSymbols.Name("The resource or entity name."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            new Option<string?>("--fields")
            {
                Description = "The resource properties as Name:type pairs separated by commas.",
            },
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat("Places files directly in the output directory."),
            CommandSymbols.Interactive());

        var command = CommandSymbols.CreateGeneratorCommand(
            "make:resource",
            "Generates an API resource view model for a response.",
            arguments,
            alias: "mr");

        command.Options.Add(arguments.Fields);

        command.SetAction(
            parseResult => ApiResourceRunner.Run(
                parseResult,
                arguments,
                input,
                output,
                error));

        return command;
    }
}

/// <summary>
/// Holds the command-line symbols used by <c>make:resource</c>.
/// </summary>
internal sealed record ApiResourceArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
    Option<string?> Fields,
    Option<bool> Force,
    Option<bool> DryRun,
    Option<bool> Flat,
    Option<bool> Interactive) : GeneratorArguments(
        Name,
        Output,
        Namespace,
        Force,
        DryRun,
        Flat,
        Interactive);
