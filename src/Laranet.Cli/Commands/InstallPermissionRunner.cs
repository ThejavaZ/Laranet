using System.CommandLine;
using System.Text.RegularExpressions;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>laranet install:permission</c> idempotently.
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
        var version = LaranetVersion.Current;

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
                $$"""
                    # Laranet Permissions

                    `install:permission` added `Laranet.Permission {{version}}` and
                    `Config/PermissionConfig.cs`. Complete these steps:

                    1. Implement `IPermissionDbContext` on `{{baseNamespace}}.DbContexts.{{contextName}}`,
                       add the three `DbSet` properties, and call `modelBuilder.ApplyLaranetPermissions()`
                       in `OnModelCreating`:

                       ```csharp
                       using Laranet.Permission;
                       using Laranet.Permission.Entities;

                       public sealed class {{contextName}}(...) : IdentityDbContext<User, IdentityRole, string>(...),
                           IPermissionDbContext
                       {
                           public DbSet<Laranet.Permission.Entities.Permission> Permissions => Set<Laranet.Permission.Entities.Permission>();
                           public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
                           public DbSet<UserPermission> UserPermissions => Set<UserPermission>();

                           protected override void OnModelCreating(ModelBuilder modelBuilder)
                           {
                               base.OnModelCreating(modelBuilder);
                               modelBuilder.ApplyLaranetPermissions();
                           }
                       }
                       ```

                    2. Add `builder.Services.AddPermissionConfiguration();` once in `Program.cs`.
                    3. Create the tables with `dotnet ef migrations add AddPermissions`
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
                    """),
        };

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
            "Follow docs/PERMISSION.md, add AddPermissionConfiguration() to Program.cs, " +
            "and run `dotnet ef migrations add AddPermissions`.");

        return 0;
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
