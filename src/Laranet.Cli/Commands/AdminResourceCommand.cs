using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the admin resource generation command.
/// </summary>
internal static class AdminResourceCommand
{
    public static Command Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new AdminResourceArguments(
            CommandSymbols.Name("The entity type to generate an admin resource for."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            new Option<string?>("--fields")
            {
                Description = "The resource fields as Name:type pairs separated by commas.",
            },
            new Option<string?>("--policy")
            {
                Description = "The authorization policy name. Defaults to Admin.<Entity>.",
            },
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat("Places files directly in the output directory."),
            CommandSymbols.Interactive());

        var command = CommandSymbols.CreateGeneratorCommand(
            "admin:resource",
            "Generates a Laranet.Admin resource class for an entity.",
            arguments);

        command.Aliases.Add("make:admin-resource");

        command.Options.Add(arguments.Fields);
        command.Options.Add(arguments.Policy);

        command.SetAction(
            parseResult => AdminResourceRunner.Run(
                parseResult,
                arguments,
                input,
                output,
                error));

        return command;
    }
}

/// <summary>
/// Holds the command-line symbols used by <c>make:admin-resource</c>.
/// </summary>
internal sealed record AdminResourceArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
    Option<string?> Fields,
    Option<string?> Policy,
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
