using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the admin installation command.
/// </summary>
internal static class AdminInstallCommand
{
    public static Command Create(
        TextWriter output,
        TextWriter error,
        TextReader input)
    {
        var outputOption = CommandSymbols.Output();
        var namespaceOption = CommandSymbols.Namespace();
        var forceOption = CommandSymbols.Force();
        var dryRunOption = CommandSymbols.DryRun();

        var command = new Command(
            "admin:install",
            "Installs the Laranet admin panel in the current application.");

        command.Options.Add(outputOption);
        command.Options.Add(namespaceOption);
        command.Options.Add(forceOption);
        command.Options.Add(dryRunOption);

        command.SetAction(
            parseResult => AdminInstallRunner.Run(
                parseResult,
                outputOption,
                namespaceOption,
                forceOption,
                dryRunOption,
                output,
                error));

        return command;
    }
}
