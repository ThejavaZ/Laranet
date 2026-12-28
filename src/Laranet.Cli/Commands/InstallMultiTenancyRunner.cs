using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>laranet install:multitenancy</c> idempotently, leaving the project compiling.
/// </summary>
internal static class InstallMultiTenancyRunner
{
    private const string MultiTenancyPackage = "Laranet.MultiTenancy";
    private const string EntityFrameworkCorePackage = "Laranet.MultiTenancy.EntityFrameworkCore";

    /// <summary>
    /// The editable tenant catalog CRUD built on the package's <c>ITenantService</c>.
    /// </summary>
    private static readonly IReadOnlyList<(string Template, string Path)> CrudFiles =
    [
        ("TenantResource", "App/Http/Contracts/TenantResource.cs"),
        ("StoreTenantRequest", "App/Http/Requests/StoreTenantRequest.cs"),
        ("UpdateTenantRequest", "App/Http/Requests/UpdateTenantRequest.cs"),
        ("StoreTenantRequestValidator", "App/Http/Validations/StoreTenantRequestValidator.cs"),
        ("UpdateTenantRequestValidator", "App/Http/Validations/UpdateTenantRequestValidator.cs"),
        ("TenantController", "App/Http/Controllers/TenantController.cs"),
        ("TenantsControllerWeb", "App/Http/Controllers/TenantsController.cs"),
        ("TenantsIndexView", "Views/Tenants/Index.cshtml"),
        ("TenantsEditView", "Views/Tenants/Edit.cshtml"),
    ];

    public static int Run(
        ParseResult parseResult,
        Option<string> outputOption,
        Option<string?> namespaceOption,
        Option<bool> forceOption,
        Option<bool> dryRunOption,
        Option<string> identityScopeOption,
        Option<bool> requireTenantOption,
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
                identityScopeOption,
                requireTenantOption,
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
        Option<string> identityScopeOption,
        Option<bool> requireTenantOption,
        TextWriter output,
        TextWriter error)
    {
        var outputDirectory = Path.GetFullPath(parseResult.GetValue(outputOption) ?? ".");
        var (_, projectDirectory, _) = InstallerSupport.RequireNet10Project(outputDirectory);
        var baseNamespace = NamespaceResolver.Resolve(
            outputDirectory,
            parseResult.GetValue(namespaceOption));
        var contextName = ProjectContextResolver.ResolveContextName(projectDirectory);
        var force = parseResult.GetValue(forceOption);
        var dryRun = parseResult.GetValue(dryRunOption);
        var identityScope = parseResult.GetValue(identityScopeOption) ?? "Shared";
        var requireTenant = parseResult.GetValue(requireTenantOption);
        var version = LaranetVersion.Current;

        // Patch the DbContext first so generated code never leaves the project broken.
        var contextFile = MultiTenancyDbContextPatcher.FindContextFile(projectDirectory, contextName)
            ?? throw new CliException(
                $"Could not find '{contextName}' in the project. " +
                "Add ITenantDbContext, a Tenants DbSet, and " +
                "modelBuilder.ApplyLaranetMultiTenancy(...) manually, then run install:multitenancy again.");

        foreach (var change in MultiTenancyDbContextPatcher.Patch(contextFile, contextName, dryRun))
        {
            output.WriteLine($"{(dryRun ? "would patch" : "patched     ")} {Path.GetFileName(contextFile)}: {change}");
        }

        var identityNote = string.Equals(identityScope, "PerTenant", StringComparison.Ordinal)
            ? "Identity users, roles, and permission rows carry a TenantId claim/column; " +
              "assign the TenantId claim when creating users and scope permission queries " +
              "in your application code."
            : "Identity users, roles, and permissions remain shared across tenants. " +
              "Use the TenantId claim on the authenticated user to scope application data.";

        var files = new List<GeneratedFile>
        {
            new(
                Path.Combine(outputDirectory, "Config", "MultiTenancyConfig.cs"),
                BuildConfig(baseNamespace, contextName)),
            new(
                Path.Combine(outputDirectory, "docs", "MULTITENANCY.md"),
                BuildDocumentation(version, contextName, identityScope, requireTenant, identityNote)),
        };

        foreach (var (template, path) in CrudFiles)
        {
            files.Add(new GeneratedFile(
                Path.Combine(outputDirectory, path),
                TemplateRenderer.Render(
                    TemplateResources.Installer($"MultiTenancy/{template}"),
                    ("{{Namespace}}", baseNamespace))));
        }

        var result = InstallerSupport.WriteFiles(
            "MultiTenancy",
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
            [MultiTenancyPackage, EntityFrameworkCorePackage],
            version,
            output,
            dryRun);

        InstallerConfigPatchers.PatchAppSettings(
            projectDirectory,
            "MultiTenancy",
            [
                ("TenantClaimType", "TenantId"),
                ("TenantPropertyName", "TenantId"),
                ("RequireTenant", requireTenant ? "true" : "false"),
                ("IdentityScope", identityScope),
                ("HeaderName", "X-Tenant"),
            ],
            dryRun,
            output);

        foreach (var change in MultiTenancyProgramPatcher.Patch(outputDirectory, projectDirectory, dryRun))
        {
            output.WriteLine($"{(dryRun ? "would patch" : "patched     ")} {change}");
        }

        if (dryRun)
        {
            return 0;
        }

        CliStyle.WriteSuccess(output, "Multi-tenancy installed.");
        CliStyle.WriteNextStep(
            output,
            "Add a TenantId claim to your users, then run `dotnet ef migrations add AddTenants`. " +
            "The tenant catalog is available at /tenants and /api/tenant.");

        return 0;
    }

    private static string BuildConfig(string baseNamespace, string contextName) =>
        $$"""
            using {{baseNamespace}}.DbContexts;
            using Laranet.MultiTenancy;

            namespace {{baseNamespace}}.Config;

            /// <summary>
            /// Registers Laranet multi-tenancy for <see cref="{{contextName}}"/>, including
            /// tenant query-filter composition, save-time validation, and the catalog service.
            /// Call <c>builder.Services.AddMultiTenancyConfiguration(builder.Configuration);</c>
            /// once in Program.cs.
            /// </summary>
            public static class MultiTenancyConfig
            {
                /// <summary>Adds tenant context, EF Core adapter, and catalog services.</summary>
                public static IServiceCollection AddMultiTenancyConfiguration(
                    this IServiceCollection services,
                    IConfiguration configuration)
                {
                    services.AddLaranetMultiTenancy(configuration);
                    services.AddLaranetMultiTenancyEntityFrameworkCore<{{contextName}}>();

                    return services;
                }
            }
            """;

    private static string BuildDocumentation(
        string version,
        string contextName,
        string identityScope,
        bool requireTenant,
        string identityNote) =>
        $$"""
            # Laranet Multi-Tenancy

            `install:multitenancy` added `Laranet.MultiTenancy {{version}}`,
            `Laranet.MultiTenancy.EntityFrameworkCore {{version}}`,
            `Config/MultiTenancyConfig.cs`, an editable tenant catalog CRUD, and
            `MultiTenancy` defaults in `appsettings.json`.

            ## What was generated

            | Area | Files |
            | --- | --- |
            | Configuration | `Config/MultiTenancyConfig.cs` |
            | DbContext | `ITenantDbContext`, `Tenants` DbSet, and `ApplyLaranetMultiTenancy(...)` in `{{contextName}}` |
            | Pipeline | `builder.Services.AddMultiTenancyConfiguration(...)` and `app.UseMiddleware<TenantResolutionMiddleware>()` |
            | API CRUD | `App/Http/Controllers/TenantController.cs` (`/api/tenant`), `TenantResource`, requests, validators |
            | Web CRUD | `App/Http/Controllers/TenantsController.cs` (`/tenants`), `Views/Tenants/Index.cshtml`, `Views/Tenants/Edit.cshtml` |
            | docs | `docs/MULTITENANCY.md` |

            ## Resolving tenants

            `ClaimTenantResolver` is the default: it reads the `TenantId` claim from the
            authenticated user (native ASP.NET Core Identity). Add that claim at sign-in,
            for example with a user claim principal factory. With `RequireTenant =
            {{(requireTenant ? "true" : "false")}}`, requests without a tenant return 401
            (anonymous) or 403 (authenticated without a tenant) when enabled.

            `X-Tenant` header resolution is **not enabled by default**. To use it, register
            `HeaderTenantResolver` explicitly and populate
            `MultiTenancy:AllowedTenants` with an allowlist; never trust arbitrary headers.

            ## Working with tenants

            Inject `ITenantContext` in application code. Entities with a string
            `TenantId` (or `CompanyId`) property are scoped automatically by a composable
            EF Core query filter that preserves soft-delete filters (ADR-0009).
            `IgnoreQueryFilters()` bypasses both filters and is a privileged operation.
            Writes are validated by `TenantSaveChangesInterceptor`; enable
            `MultiTenancy:StampNewEntities` to stamp new rows from the context.

            ## Identity and permissions (`IdentityScope = {{identityScope}}`)

            {{identityNote}}

            Multi-tenancy is strictly opt-in: a project without `install:multitenancy`
            has no tenant middleware, packages, or runtime cost.

            ## Next steps

            1. Add a `TenantId` claim to Identity users and seed your tenant catalog.
            2. Run `dotnet ef migrations add AddTenants` and apply the migration yourself.
            3. Browse `/tenants` (cookie auth) or call `/api/tenant` (JWT auth).
            """;
}
