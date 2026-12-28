using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>laranet install:permission</c> idempotently, leaving the project compiling.
/// </summary>
internal static class InstallPermissionRunner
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
        var (projectFile, projectDirectory, projectContent) =
            InstallerSupport.RequireNet10Project(outputDirectory);

        if (!projectContent.Contains("Microsoft.AspNetCore.Identity.EntityFrameworkCore", StringComparison.Ordinal) &&
            !projectContent.Contains("Microsoft.AspNetCore.Identity", StringComparison.Ordinal))
        {
            throw new CliException(
                $"'{projectFile}' does not reference ASP.NET Core Identity. " +
                "install:permission builds on Identity roles and users.");
        }

        var baseNamespace = NamespaceResolver.Resolve(
            outputDirectory,
            parseResult.GetValue(namespaceOption));
        var contextName = ProjectContextResolver.ResolveContextName(projectDirectory);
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
                BuildPermissionConfig(baseNamespace, contextName, includeEndpoints)),
            new(
                Path.Combine(outputDirectory, "docs", "PERMISSION.md"),
                BuildDocumentation(
                    version,
                    contextName,
                    includeEndpoints)),
        };

        if (includeEndpoints)
        {
            // Every file lives in the application so the developer can edit it; the
            // package only provides the runtime contracts (IPermissionService,
            // IPermissionStore) and the cache invalidation they own.
            // Templates declare their own sub-namespace ({{Namespace}}.App.Http...),
            // so they only need the application root namespace.
            foreach (var (template, path) in EndpointsFiles)
            {
                files.Add(new GeneratedFile(
                    Path.Combine(outputDirectory, path),
                    TemplateRenderer.Render(
                        TemplateResources.Installer($"Permission/{template}"),
                        ("{{Namespace}}", baseNamespace),
                        ("{{DbContext}}", contextName))));
            }
        }

        var result = InstallerSupport.WriteFiles(
            "Permission",
            files,
            outputDirectory,
            force,
            dryRun,
            output,
            error);

        if (result != 0)
        {
            return result;
        }

        InstallerSupport.EnsurePackages(
            outputDirectory,
            [PermissionPackage],
            version,
            output,
            dryRun);

        if (dryRun)
        {
            if (scaffoldMigration)
            {
                output.WriteLine("would scaffold AddPermissions migration (not applied)");
            }

            return 0;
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
            " to Program.cs, then run `dotnet ef migrations add AddPermissions`." +
            (includeEndpoints
                ? " Roles and permissions are ready at /roles and /permissions."
                : string.Empty));

        return 0;
    }

    /// <summary>
    /// The editable CRUD stack generated by <c>--endpoints</c>: API controllers, web
    /// controllers, services, repository, contracts, requests, validators, and views.
    /// </summary>
    private static readonly IReadOnlyList<(string Template, string Path)> EndpointsFiles =
    [
        ("RoleController", "App/Http/Controllers/RoleController.cs"),
        ("PermissionController", "App/Http/Controllers/PermissionController.cs"),
        ("RolesControllerWeb", "App/Http/Controllers/RolesController.cs"),
        ("PermissionsControllerWeb", "App/Http/Controllers/PermissionsController.cs"),
        ("UsersControllerWeb", "App/Http/Controllers/UsersController.cs"),
        ("IRoleService", "App/Services/Interfaces/IRoleService.cs"),
        ("RoleService", "App/Services/RoleService.cs"),
        ("IPermissionCatalogService", "App/Services/Interfaces/IPermissionCatalogService.cs"),
        ("PermissionCatalogService", "App/Services/PermissionCatalogService.cs"),
        ("IPermissionRepository", "App/Http/Repository/IPermissionRepository.cs"),
        ("PermissionRepository", "App/Http/Repository/PermissionRepository.cs"),
        ("RoleResource", "App/Http/Contracts/RoleResource.cs"),
        ("PermissionResource", "App/Http/Contracts/PermissionResource.cs"),
        ("StoreRoleRequest", "App/Http/Requests/StoreRoleRequest.cs"),
        ("UpdateRoleRequest", "App/Http/Requests/UpdateRoleRequest.cs"),
        ("StorePermissionRequest", "App/Http/Requests/StorePermissionRequest.cs"),
        ("UpdatePermissionRequest", "App/Http/Requests/UpdatePermissionRequest.cs"),
        ("StoreRoleRequestValidator", "App/Http/Validations/StoreRoleRequestValidator.cs"),
        ("UpdateRoleRequestValidator", "App/Http/Validations/UpdateRoleRequestValidator.cs"),
        ("StorePermissionRequestValidator", "App/Http/Validations/StorePermissionRequestValidator.cs"),
        ("UpdatePermissionRequestValidator", "App/Http/Validations/UpdatePermissionRequestValidator.cs"),
        ("RolesIndexView", "Views/Roles/Index.cshtml"),
        ("RolesEditView", "Views/Roles/Edit.cshtml"),
        ("RolesPermissionsView", "Views/Roles/Permissions.cshtml"),
        ("PermissionsIndexView", "Views/Permissions/Index.cshtml"),
        ("PermissionsEditView", "Views/Permissions/Edit.cshtml"),
        ("UsersIndexView", "Views/Users/Index.cshtml"),
        ("UsersCreateView", "Views/Users/Create.cshtml"),
        ("UsersEditView", "Views/Users/Edit.cshtml"),
        ("UsersRolesView", "Views/Users/Roles.cshtml"),
    ];

    /// <summary>
    /// Builds <c>Config/PermissionConfig.cs</c>, including the application service
    /// registrations when the editable CRUD stack was generated.
    /// </summary>
    private static string BuildPermissionConfig(
        string baseNamespace,
        string contextName,
        bool includeEndpoints)
    {
        var extraUsings = includeEndpoints
            ? $"using {baseNamespace}.App.Http.Repository;\n" +
              $"using {baseNamespace}.Services;\n" +
              $"using {baseNamespace}.Services.Interfaces;\n"
            : string.Empty;
        var extraRegistrations = includeEndpoints
            ? "            services.AddScoped<IRoleService, RoleService>();\n" +
              "            services.AddScoped<IPermissionCatalogService, PermissionCatalogService>();\n" +
              "            services.AddScoped<IPermissionRepository, PermissionRepository>();\n"
            : string.Empty;

        return $$"""
            using {{baseNamespace}}.DbContexts;
            {{extraUsings}}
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
            {{extraRegistrations}}
                    return services;
                }
            }
            """;
    }

    private static string BuildDocumentation(
        string version,
        string contextName,
        bool includeEndpoints)
    {
        var endpointsSection = includeEndpoints
            ? """

              ## Editable CRUD stack

              `install:permission --endpoints` generated application code instead of
              delegating to the package, so every rule stays in your project:

              | Area | Generated files |
              | --- | --- |
              | API controllers (JWT) | `App/Http/Controllers/RoleController.cs`, `PermissionController.cs` |
              | Web controllers (cookie) | `App/Http/Controllers/RolesController.cs`, `PermissionsController.cs` |
              | Views | `Views/Roles/Index.cshtml`, `Views/Roles/Permissions.cshtml`, `Views/Permissions/Index.cshtml`, `Views/Permissions/Edit.cshtml` |
              | Services | `App/Services/RoleService.cs`, `PermissionCatalogService.cs` and their interfaces |
              | Repository | `App/Http/Repository/PermissionRepository.cs` and its interface |
              | Contracts | `App/Http/Contracts/RoleResource.cs`, `PermissionResource.cs` |
              | Requests | `App/Http/Requests/StoreRoleRequest.cs`, `UpdateRoleRequest.cs`, `StorePermissionRequest.cs`, `UpdatePermissionRequest.cs` |
              | Validators | `App/Http/Validations/*Validator.cs` (registered by `AddLaranetValidation`) |

              Routes: `/roles`, `/roles/{id}` (assign permissions), `/permissions`,
              `/permissions/{id}/edit` require the Identity cookie; `/api/role` and
              `/api/permission` require a JWT. `Config/PermissionConfig.cs` registers
              the generated services and repository.

              `IPermissionService` is still used for create, delete, and assignments
              because only it invalidates the effective-permission cache; the repository
              owns reads and description edits.

              The package's `MapLaranetPermissionEndpoints()` remains published for
              compatibility but is no longer generated. Read-only Identity inspection
              stays at `/security/logins` and `/security/tokens`.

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
            [Permission("users.view")]
            [HttpGet]
            public IActionResult Index() => ...

            await permissions.CreatePermissionAsync("users.view");
            await permissions.AssignToRoleAsync("Administrator", "users.view");
            await permissions.AssignToUserAsync(userId, "users.delete");
            await permissions.DenyToUserAsync(userId, "users.delete");
            ```

            Effective precedence: direct user denial > direct user grant >
            role grants > deny by default. Roles remain owned by Identity.
            {{endpointsSection}}
            """;
    }


}
