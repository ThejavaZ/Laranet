using System.CommandLine;

namespace Laranet.Cli.Commands;

/// <summary>
/// Prints the available commands grouped by family.
/// </summary>
internal static class ListCommand
{
    private static readonly (string Group, string[] Commands)[] Groups =
    [
        ("Project and generation", new[]
        {
            "new",
            "make:model",
            "make:entity",
            "make:service",
            "make:controller",
            "make:middleware",
            "make:all",
            "make:resource",
            "make:crud",
            "make:repository",
            "make:page",
            "make:view",
            "make:component",
            "make:enum",
            "make:mail",
            "make:request",
            "make:command",
            "make:query",
            "make:handler",
            "make:config",
        }),
        ("Database", new[]
        {
            "make:dbcontext",
            "make:migration",
            "migrate",
            "migrate:fresh",
        }),
        ("Diagnostics", new[]
        {
            "doctor",
            "route:list",
            "admin:check",
        }),
        ("Administration", new[]
        {
            "install:permission",
            "install:admin",
            "install:mail",
            "admin:install",
            "admin:resource",
            "admin:user",
        }),
        ("Information", new[]
        {
            "list",
            "--help",
            "--version",
        }),
    ];

    private static readonly Dictionary<string, string> Descriptions = new(StringComparer.Ordinal)
    {
        ["new"] = "Creates a new Laranet project.",
        ["make:model"] = "Generates a model class.",
        ["make:entity"] = "Generates a persisted entity, EF configuration, and DbSet.",
        ["make:service"] = "Generates a service class.",
        ["make:controller"] = "Generates an ASP.NET Core controller.",
        ["make:middleware"] = "Generates an ASP.NET Core middleware.",
        ["make:all"] = "Generates a model, service, and controller together.",
        ["make:resource"] = "Generates an API resource view model.",
        ["make:crud"] = "Generates an entity, DTOs, and CRUD endpoints.",
        ["make:repository"] = "Generates an optional repository scaffold.",
        ["make:page"] = "Generates a Razor page with a route derived from its path.",
        ["make:view"] = "Generates a standalone Razor view.",
        ["make:component"] = "Generates a reusable Razor partial under Views/Shared/Components.",
        ["make:enum"] = "Generates a C# enum with values, type, and [Flags].",
        ["make:mail"] = "Generates an IMailable class, optionally with a Razor view.",
        ["make:request"] = "Generates a request DTO and its FluentValidation validator.",
        ["make:command"] = "Generates a command, optionally with a handler.",
        ["make:query"] = "Generates a query, optionally with a handler.",
        ["make:handler"] = "Generates a handler for a command or query.",
        ["make:config"] = "Generates options and registration code.",
        ["install:permission"] = "Installs the optional roles and permissions integration.",
        ["install:admin"] = "Installs the experimental admin panel with EF Core adapter.",
        ["install:mail"] = "Installs optional Laranet.Mail with Mailpit defaults.",
        ["admin:install"] = "Installs the admin panel in the application.",
        ["admin:resource"] = "Generates an AdminResource class for an entity.",
        ["admin:user"] = "Generates a seeder for the first admin user.",
        ["admin:check"] = "Validates the admin installation.",
        ["make:dbcontext"] = "Generates a DbContext, configurations, and design-time factory.",
        ["make:migration"] = "Adds an EF migration under Database/Migrations.",
        ["migrate"] = "Applies pending migrations.",
        ["migrate:fresh"] = "Recreates the database and reapplies every migration.",
        ["doctor"] = "Checks dependencies, versions, and project risks.",
        ["route:list"] = "Lists routes declared in Routes/Web.cs and Routes/Api.cs.",
        ["list"] = "Lists the available commands.",
        ["--help"] = "Shows help and usage information.",
        ["--version"] = "Shows the installed version.",
    };

    public static Command Create(TextWriter output)
    {
        var command = new Command("list", "Lists the available commands.");

        command.SetAction(_ =>
        {
            CliStyle.WriteHeader(output, "Available commands:");
            output.WriteLine();

            var maxName = Groups
                .SelectMany(group => group.Commands)
                .Max(name => name.Length);

            foreach (var (group, commands) in Groups)
            {
                CliStyle.WriteHeader(output, group);
                output.WriteLine();

                foreach (var name in commands)
                {
                    var description = Descriptions.TryGetValue(name, out var value)
                        ? value
                        : string.Empty;
                    var padded = name.PadRight(maxName);

                    output.Write("  ");
                    CliStyle.WriteCommand(output, padded);
                    output.Write("  ");
                    output.WriteLine(description);
                }

                output.WriteLine();
            }

            CliStyle.WriteNextStep(output, "laranet <command> --help");
            return 0;
        });

        return command;
    }
}
