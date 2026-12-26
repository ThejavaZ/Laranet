using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the <c>install:*</c> commands for optional Laranet capabilities.
/// </summary>
internal static class InstallCommands
{
    public static Command CreatePermission(
        TextWriter output,
        TextWriter error)
    {
        var outputOption = CommandSymbols.Output();
        var namespaceOption = CommandSymbols.Namespace();
        var forceOption = CommandSymbols.Force();
        var dryRunOption = CommandSymbols.DryRun();
        var migrationOption = new Option<bool>("--migration")
        {
            Description =
                "Scaffolds an 'AddPermissions' EF Core migration. Never applies migrations.",
        };
        var endpointsOption = new Option<bool>("--endpoints")
        {
            Description =
                "Generates optional role/permission HTTP endpoints and read-only Identity inspection.",
        };

        var command = new Command(
            "install:permission",
            "Installs the optional Identity-based permission integration into an existing project.");

        command.Options.Add(outputOption);
        command.Options.Add(namespaceOption);
        command.Options.Add(forceOption);
        command.Options.Add(dryRunOption);
        command.Options.Add(migrationOption);
        command.Options.Add(endpointsOption);

        command.SetAction(parseResult => InstallPermissionRunner.Run(
            parseResult,
            outputOption,
            namespaceOption,
            forceOption,
            dryRunOption,
            migrationOption,
            endpointsOption,
            output,
            error));

        return command;
    }
}
