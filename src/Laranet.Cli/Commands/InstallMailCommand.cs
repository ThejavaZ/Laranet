using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the <c>install:mail</c> command.
/// </summary>
internal static class InstallMailCommand
{
    public static Command Create(TextWriter output, TextWriter error)
    {
        var outputOption = CommandSymbols.Output();
        var namespaceOption = CommandSymbols.Namespace();
        var forceOption = CommandSymbols.Force();
        var dryRunOption = CommandSymbols.DryRun();

        var command = new Command(
            "install:mail",
            "Installs the optional Laranet.Mail integration with Mailpit defaults.");

        command.Options.Add(outputOption);
        command.Options.Add(namespaceOption);
        command.Options.Add(forceOption);
        command.Options.Add(dryRunOption);

        command.SetAction(parseResult => InstallMailRunner.Run(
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
