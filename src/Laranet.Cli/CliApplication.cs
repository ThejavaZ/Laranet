using System.CommandLine;
using Laranet.Cli.Commands;

namespace Laranet.Cli;

/// <summary>
/// Builds and executes the command-line application.
/// </summary>
internal static class CliApplication
{
    public static RootCommand CreateRootCommand(
        TextWriter? output = null,
        TextWriter? error = null,
        TextReader? input = null)
    {
        output ??= Console.Out;
        error ??= Console.Error;
        input ??= Console.In;

        var rootCommand = new RootCommand(
            "Creates Laranet projects and generates application code from the command line.");

        rootCommand.Subcommands.Add(ListCommand.Create(output));
        rootCommand.Subcommands.Add(NewCommand.Create(output, error, input));
        rootCommand.Subcommands.Add(DoctorCommand.Create(output, error));
        rootCommand.Subcommands.Add(RouteListCommand.Create(output, error));
        rootCommand.Subcommands.Add(MigrationCommands.CreateMigrate(output, error));
        rootCommand.Subcommands.Add(MigrationCommands.CreateMigrateFresh(output, error));
        rootCommand.Subcommands.Add(MigrationCommands.CreateMakeMigration(output, error));
        rootCommand.Subcommands.Add(InstallCommands.CreatePermission(output, error));
        rootCommand.Subcommands.Add(InstallAdminCommand.Create(output, error));
        rootCommand.Subcommands.Add(InstallMailCommand.Create(output, error));
        rootCommand.Subcommands.Add(InstallMultiTenancyCommand.Create(output, error));

        foreach (var command in MakeCommands.Create(output, error, input))
        {
            rootCommand.Subcommands.Add(command);
        }

        return rootCommand;
    }

    public static int Execute(
        string[] args,
        TextWriter? output = null,
        TextWriter? error = null,
        TextReader? input = null)
    {
        ConsoleInteraction.ResetCancellation();
        output ??= Console.Out;
        error ??= Console.Error;
        input ??= Console.In;

        var rootCommand = CreateRootCommand(output, error, input);
        var knownCommands = CollectCommandNames(rootCommand);
        var knownOptions = CollectOptionNames(rootCommand);

        foreach (var token in args.Skip(1))
        {
            if (!token.StartsWith("-", StringComparison.Ordinal) || token.Length < 2)
            {
                continue;
            }

            var flag = token.Split('=', 2)[0];

            if (knownOptions.Contains(flag))
            {
                continue;
            }

            var alias = flag.TrimStart('-');

            if (knownCommands.Contains(alias))
            {
                CliStyle.WriteError(
                    error,
                    $"option '{token}' was not recognized.",
                    $"did you mean `laranet {alias} <name>`?");
                return 1;
            }
        }

        if (args.Length > 0 && !args[0].StartsWith("-", StringComparison.Ordinal)
            && !knownCommands.Contains(args[0]))
        {
            var suggestion = CliStyle.FindClosest(args[0], knownCommands);

            if (suggestion is not null)
            {
                CliStyle.WriteError(
                    error,
                    $"command '{args[0]}' was not found.",
                    $"did you mean `{suggestion}`?");
                return 1;
            }
        }

        if (!Console.IsInputRedirected && !Console.IsOutputRedirected)
        {
            Console.CancelKeyPress += (_, eventArgs) =>
            {
                eventArgs.Cancel = true;
                ConsoleInteraction.RequestCancellation();
            };
        }

        var configuration = new InvocationConfiguration
        {
            Output = output,
            Error = error,
        };

        return rootCommand.Parse(args).Invoke(configuration);
    }

    private static HashSet<string> CollectOptionNames(RootCommand rootCommand)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);

        foreach (var command in new[] { rootCommand }.Concat(rootCommand.Subcommands))
        {
            foreach (var option in command.Options)
            {
                names.Add(option.Name);

                foreach (var alias in option.Aliases)
                {
                    names.Add(alias);
                }
            }
        }

        return names;
    }

    private static HashSet<string> CollectCommandNames(RootCommand rootCommand)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);

        foreach (var command in rootCommand.Subcommands)
        {
            names.Add(command.Name);

            foreach (var alias in command.Aliases)
            {
                names.Add(alias);
            }
        }

        return names;
    }
}
