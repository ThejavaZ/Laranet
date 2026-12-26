using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the <c>install:admin</c> command.
/// </summary>
internal static class InstallAdminCommand
{
    public static Command Create(TextWriter output, TextWriter error)
    {
        var outputOption = CommandSymbols.Output();
        var namespaceOption = CommandSymbols.Namespace();
        var forceOption = CommandSymbols.Force();
        var dryRunOption = CommandSymbols.DryRun();
        var standaloneAuth = new Option<bool>("--standalone-auth")
        {
            Description =
                "Configures the experimental standalone Admin authentication store " +
                "(AdminAuthenticationDbContext).",
        };

        var command = new Command(
            "install:admin",
            "Installs the experimental Laranet Admin panel and its EF Core adapter.");

        command.Options.Add(outputOption);
        command.Options.Add(namespaceOption);
        command.Options.Add(forceOption);
        command.Options.Add(dryRunOption);
        command.Options.Add(standaloneAuth);

        command.SetAction(parseResult => InstallAdminRunner.Run(
            parseResult,
            outputOption,
            namespaceOption,
            forceOption,
            dryRunOption,
            standaloneAuth,
            output,
            error));

        return command;
    }
}
