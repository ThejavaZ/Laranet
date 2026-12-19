using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the admin user seeder generation command.
/// </summary>
internal static class AdminUserCommand
{
    public static Command Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var arguments = new AdminUserArguments(
            CommandSymbols.Name("The seeder class name."),
            CommandSymbols.Output(),
            CommandSymbols.Namespace(),
            CommandSymbols.Force(),
            CommandSymbols.DryRun(),
            CommandSymbols.Flat("Places files directly in the output directory."),
            CommandSymbols.Interactive());

        var command = CommandSymbols.CreateGeneratorCommand(
            "admin:user",
            "Generates a seeder for the first admin user.",
            arguments);

        command.SetAction(
            parseResult => AdminUserRunner.Run(
                parseResult,
                arguments,
                input,
                output,
                error));

        return command;
    }
}

/// <summary>
/// Holds the command-line symbols used by <c>admin:user</c>.
/// </summary>
internal sealed record AdminUserArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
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
