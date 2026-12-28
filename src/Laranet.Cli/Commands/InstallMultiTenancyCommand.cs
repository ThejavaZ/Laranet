using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Creates the <c>install:multitenancy</c> command.
/// </summary>
internal static class InstallMultiTenancyCommand
{
    public static Command Create(TextWriter output, TextWriter error)
    {
        var outputOption = CommandSymbols.Output();
        var namespaceOption = CommandSymbols.Namespace();
        var forceOption = CommandSymbols.Force();
        var dryRunOption = CommandSymbols.DryRun();
        var identityScopeOption = new Option<string>("--identity-scope")
        {
            Description =
                "Whether Identity and permission tables are Shared (default) or PerTenant.",
            DefaultValueFactory = _ => "Shared",
        };
        identityScopeOption.AcceptOnlyFromAmong("Shared", "PerTenant");
        var requireTenantOption = new Option<bool>("--require-tenant")
        {
            Description =
                "Fail requests without a resolved tenant (401/403). Can be changed in appsettings.json.",
        };

        var command = new Command(
            "install:multitenancy",
            "Installs the optional multi-tenancy integration and editable tenant catalog CRUD.");

        command.Options.Add(outputOption);
        command.Options.Add(namespaceOption);
        command.Options.Add(forceOption);
        command.Options.Add(dryRunOption);
        command.Options.Add(identityScopeOption);
        command.Options.Add(requireTenantOption);

        command.SetAction(parseResult => InstallMultiTenancyRunner.Run(
            parseResult,
            outputOption,
            namespaceOption,
            forceOption,
            dryRunOption,
            identityScopeOption,
            requireTenantOption,
            output,
            error));

        return command;
    }
}
