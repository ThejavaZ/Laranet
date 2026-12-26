using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Prints the available commands grouped by family.
/// </summary>
internal static class ListCommand
{
    private static readonly (string Group, string[] Commands)[] Groups =
    [
        ("Proyecto y generación", new[]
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
            "make:request",
            "make:command",
            "make:query",
            "make:handler",
            "make:config",
            "admin:resource",
        }),
        ("Base de datos", new[]
        {
            "make:dbcontext",
            "make:migration",
            "migrate",
            "migrate:fresh",
        }),
        ("Diagnóstico", new[]
        {
            "doctor",
            "route:list",
            "admin:check",
        }),
        ("Administración", new[]
        {
            "install:permission",
            "admin:install",
            "admin:resource",
            "admin:user",
        }),
        ("Información", new[]
        {
            "list",
            "--help",
            "--version",
        }),
    ];

    private static readonly Dictionary<string, string> Descriptions = new(StringComparer.Ordinal)
    {
        ["new"] = "Crea un proyecto Laranet.",
        ["make:model"] = "Genera una clase de modelo.",
        ["make:entity"] = "Genera una entidad persistida, su configuración EF y su DbSet.",
        ["make:service"] = "Genera una clase de servicio.",
        ["make:controller"] = "Genera un controlador ASP.NET Core.",
        ["make:middleware"] = "Genera un middleware ASP.NET Core.",
        ["make:all"] = "Genera modelo, servicio y controlador juntos.",
        ["make:resource"] = "Genera un view model API Resource.",
        ["make:crud"] = "Genera una entidad, DTOs y endpoints CRUD.",
        ["make:repository"] = "Genera un scaffold opcional de repositorio.",
        ["make:page"] = "Genera una página Razor con ruta derivada de su ruta.",
        ["make:view"] = "Genera una vista Razor independiente.",
        ["make:request"] = "Genera un DTO de petición y su validador FluentValidation.",
        ["make:command"] = "Genera un comando, opcionalmente con handler.",
        ["make:query"] = "Genera una consulta, opcionalmente con handler.",
        ["make:handler"] = "Genera un handler para un comando o consulta.",
        ["make:config"] = "Genera opciones y registro de configuración.",
        ["admin:resource"] = "Genera una clase AdminResource para una entidad.",
        ["install:permission"] = "Instala la integración opcional de roles y permisos.",
        ["admin:install"] = "Instala el panel admin en la aplicación.",
        ["admin:user"] = "Genera un seeder para el primer usuario admin.",
        ["admin:check"] = "Valida la instalación del panel admin.",
        ["make:dbcontext"] = "Genera un DbContext, configuraciones y factory.",
        ["make:migration"] = "Añade una migración EF en Database/Migrations.",
        ["migrate"] = "Aplica las migraciones pendientes.",
        ["migrate:fresh"] = "Recrea la base de datos y aplica todas las migraciones.",
        ["doctor"] = "Verifica dependencias, versiones y riesgos del proyecto.",
        ["route:list"] = "Muestra las rutas declaradas en Routes/Web.cs y Routes/Api.cs.",
        ["list"] = "Muestra los comandos disponibles.",
        ["--help"] = "Muestra ayuda e información de uso.",
        ["--version"] = "Muestra la versión instalada.",
    };

    public static Command Create(TextWriter output)
    {
        var command = new Command("list", "Lists the available commands.");

        command.SetAction(_ =>
        {
            CliStyle.WriteHeader(output, "Comandos disponibles:");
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

            CliStyle.WriteNextStep(output, "laranet <comando> --help");
            return 0;
        });

        return command;
    }
}
