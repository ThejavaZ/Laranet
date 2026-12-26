using System.CommandLine;
using System.Text.RegularExpressions;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>laranet install:permission</c> idempotently, leaving the project compiling.
/// </summary>
internal static partial class InstallPermissionRunner
{
    private const string PermissionPackage = "Laranet.Permission";

    public static int Run(
        ParseResult parseResult,
        Option<string> outputOption,
        Option<string?> namespaceOption,
        Option<bool> forceOption,
        Option<bool> dryRunOption,
        Option<bool> migrationOption,
        Option<bool> endpointsOption,
        TextWriter output,
        TextWriter error)
    {
        return CliGuard.Run(
            () => Execute(
                parseResult,
                outputOption,
                namespaceOption,
                forceOption,
                dryRunOption,
                migrationOption,
                endpointsOption,
                output,
                error),
            error);
    }

    private static int Execute(
        ParseResult parseResult,
        Option<string> outputOption,
        Option<string?> namespaceOption,
        Option<bool> forceOption,
        Option<bool> dryRunOption,
        Option<bool> migrationOption,
        Option<bool> endpointsOption,
        TextWriter output,
        TextWriter error)
    {
        var outputDirectory = Path.GetFullPath(parseResult.GetValue(outputOption) ?? ".");
        var projectFile = ProjectResolver.Resolve(outputDirectory);
        var projectDirectory = Path.GetDirectoryName(projectFile)!;
        var projectContent = File.ReadAllText(projectFile);

        ValidateProject(projectContent, projectFile);

        var baseNamespace = NamespaceResolver.Resolve(
            outputDirectory,
            parseResult.GetValue(namespaceOption));
        var contextName = ResolveContextName(projectDirectory);
        var force = parseResult.GetValue(forceOption);
        var dryRun = parseResult.GetValue(dryRunOption);
        var scaffoldMigration = parseResult.GetValue(migrationOption);
        var includeEndpoints = parseResult.GetValue(endpointsOption);
        var version = LaranetVersion.Current;

        var contextFile = PermissionDbContextPatcher.FindContextFile(projectDirectory, contextName)
            ?? throw new CliException(
                $"Could not find '{contextName}' in the project. " +
                "Add the IPermissionDbContext interface, the three permission DbSets, and " +
                "modelBuilder.ApplyLaranetPermissions() manually, then run install:permission again.");

        // Patch the DbContext first so PermissionConfig.cs never leaves the project broken.
        foreach (var change in PermissionDbContextPatcher.Patch(contextFile, dryRun))
        {
            output.WriteLine($"{(dryRun ? "would patch" : "patched     ")} {Path.GetFileName(contextFile)}: {change}");
        }

        var files = new List<GeneratedFile>
        {
            new(
                Path.Combine(outputDirectory, "Config", "PermissionConfig.cs"),
                $$"""
                    using {{baseNamespace}}.DbContexts;

                    namespace {{baseNamespace}}.Config;

                    /// <summary>
                    /// Registers Laranet permissions for <see cref="{{contextName}}"/>.
                    /// Call <c>builder.Services.AddPermissionConfiguration();</c> once in Program.cs.
                    /// </summary>
                    public static class PermissionConfig
                    {
                        /// <summary>
                        /// Adds the permission store, service, cache, and authorization integration.
                        /// </summary>
                        public static IServiceCollection AddPermissionConfiguration(
                            this IServiceCollection services)
                        {
                            services.AddLaranetPermissions<{{contextName}}>();

                            return services;
                        }
                    }
                    """),
            new(
                Path.Combine(outputDirectory, "docs", "PERMISSION.md"),
                BuildDocumentation(
                    version,
                    contextName,
                    includeEndpoints)),
        };

        if (includeEndpoints)
        {
            files.Add(new GeneratedFile(
                Path.Combine(outputDirectory, "Routes", "PermissionEndpoints.cs"),
                $$"""
                    namespace {{baseNamespace}}.Routes;

                    /// <summary>
                    /// Optional role, permission, and read-only Identity inspection endpoints.
                    /// Call <c>app.MapPermissionEndpoints();</c> once in Program.cs.
                    /// </summary>
                    public static class PermissionEndpoints
                    {
                        /// <summary>
                        /// Maps the Laranet permission endpoints (all require authentication).
                        /// </summary>
                        public static IEndpointRouteBuilder MapPermissionEndpoints(
                            this IEndpointRouteBuilder endpoints) =>
                            endpoints.MapLaranetPermissionEndpoints();
                    }
                    """));
        }

        var writer = new GenerationWriter(output, error, outputDirectory);
        var result = writer.Write(
            new GenerationPlan("Permission", files),
            new GenerationOptions(force, dryRun));

        if (result != 0)
        {
            return result;
        }

        var hasPackage = PackageInstaller.HasPackage(outputDirectory, PermissionPackage);

        if (dryRun)
        {
            if (!hasPackage)
            {
                output.WriteLine($"would add      PackageReference {PermissionPackage} {version}");
            }

            if (scaffoldMigration)
            {
                output.WriteLine("would scaffold AddPermissions migration (not applied)");
            }

            return 0;
        }

        if (PackageInstaller.EnsurePackage(outputDirectory, PermissionPackage, version) is { } added)
        {
            output.WriteLine($"added          PackageReference {added} {version}");
        }

        if (scaffoldMigration)
        {
            var runner = new DotNetProcessRunner();

            foreach (var step in MigrationPlanner.CreateMigration("AddPermissions"))
            {
                var exitCode = runner.Run(step.Arguments, projectDirectory, output, error, step.Environment);

                if (exitCode != 0)
                {
                    return exitCode;
                }
            }
        }

        CliStyle.WriteSuccess(output, "Permission integration installed.");
        CliStyle.WriteNextStep(
            output,
            "Add builder.Services.AddPermissionConfiguration();" +
            (includeEndpoints ? " and app.MapPermissionEndpoints();" : string.Empty) +
            " to Program.cs, then run `dotnet ef migrations add AddPermissions`.");

        return 0;
    }

    private static string BuildDocumentation(
        string version,
        string contextName,
        bool includeEndpoints)
    {
        var endpointsSection = includeEndpoints
            ? """

              ## Optional HTTP endpoints

              `install:permission --endpoints` generated `Routes/PermissionEndpoints.cs`.
              Add `app.MapPermissionEndpoints();` once in `Program.cs`. All routes require
              authentication:

              | Route | Purpose |
              | --- | --- |
              | `GET/POST /api/permissions`, `DELETE /api/permissions/{name}` | Permission catalog (managed through `IPermissionService`). |
              | `GET/POST /api/roles`, `DELETE /api/roles/{name}` | Identity roles (managed through `RoleManager<IdentityRole>`). |
              | `GET/POST/DELETE /api/roles/{roleName}/permissions[/{permissionName}]` | Role permission assignments. |
              | `GET/POST/DELETE /api/users/{userId}/permissions[/{permissionName}]` | Direct grants, `.../deny` for explicit denials, and effective permissions. |
              | `GET /api/audit/identity` | **Read-only** inspection of Identity and permission tables (tokens masked). |

              Edit `Routes/PermissionEndpoints.cs` to add authorization policies such as
              `RequireAuthorization("permissions.manage")` before exposing management routes.

              """
            : string.Empty;

        return $$"""
            # Laranet Permissions

            `install:permission` added `Laranet.Permission {{version}}`, patched
            `{{contextName}}` to implement `IPermissionDbContext` with the three permission
            `DbSet` properties and `modelBuilder.ApplyLaranetPermissions()`, and generated
            `Config/PermissionConfig.cs`.

            ## Remaining steps

            1. Add `builder.Services.AddPermissionConfiguration();` once in `Program.cs`.
            2. Create the tables with `dotnet ef migrations add AddPermissions`
               (or re-run `laranet install:permission --migration`).
               Migrations are never applied automatically.

            ## Usage

            ```csharp
            [Permission("students.view")]
            [HttpGet]
            public IActionResult Index() => ...

            await permissions.CreatePermissionAsync("students.view");
            await permissions.AssignToRoleAsync("Administrator", "students.view");
            await permissions.AssignToUserAsync(userId, "students.delete");
            await permissions.DenyToUserAsync(userId, "students.delete");
            ```

            Effective precedence: direct user denial > direct user grant >
            role grants > deny by default. Roles remain owned by Identity.
            {{endpointsSection}}
            """;
    }

    private static void ValidateProject(string projectContent, string projectFile)
    {
        if (!projectContent.Contains("net10.0", StringComparison.Ordinal))
        {
            throw new CliException(
                $"'{projectFile}' does not target net10.0. " +
                "install:permission requires a .NET 10 project.");
        }

        if (!projectContent.Contains("Microsoft.AspNetCore.Identity.EntityFrameworkCore", StringComparison.Ordinal) &&
            !projectContent.Contains("Microsoft.AspNetCore.Identity", StringComparison.Ordinal))
        {
            throw new CliException(
                $"'{projectFile}' does not reference ASP.NET Core Identity. " +
                "install:permission builds on Identity roles and users.");
        }
    }

    private static string ResolveContextName(string projectDirectory)
    {
        var databaseConfig = Path.Combine(projectDirectory, "Config", "DatabaseConfig.cs");

        if (File.Exists(databaseConfig))
        {
            var match = ContextRegex().Match(File.ReadAllText(databaseConfig));

            if (match.Success)
            {
                return match.Groups["name"].Value;
            }
        }

        return "AppDbContext";
    }

    [GeneratedRegex(@"AddDbContext<(?<name>[A-Za-z_][A-Za-z0-9_]*)>")]
    private static partial Regex ContextRegex();
}
