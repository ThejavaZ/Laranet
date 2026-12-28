using Laranet.Cli;
using Laranet.Cli.Generation;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class InstallPermissionTests
{
    [Fact]
    public void PackageInstaller_ShouldAddReferenceOnce()
    {
        using var directory = new TemporaryDirectory();
        var projectFile = directory.GetPath("App.csproj");
        File.WriteAllText(
            projectFile,
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <ItemGroup>\n" +
            "    <PackageReference Include=\"Laranet.Data\" Version=\"0.4.10\" />\n" +
            "  </ItemGroup>\n" +
            "</Project>\n");

        Assert.Equal(
            "Laranet.Permission",
            PackageInstaller.EnsurePackage(directory.Root, "Laranet.Permission", "0.4.10"));
        Assert.Null(
            PackageInstaller.EnsurePackage(directory.Root, "Laranet.Permission", "0.4.10"));

        var content = File.ReadAllText(projectFile);

        Assert.Equal(
            1,
            content.Split("Include=\"Laranet.Permission\"", StringSplitOptions.None).Length - 1);
        Assert.Contains("Version=\"0.4.10\"", content);
    }

    [Fact]
    public void PackageInstaller_ShouldCreateItemGroup_WhenNoneExists()
    {
        using var directory = new TemporaryDirectory();
        var projectFile = directory.GetPath("App.csproj");
        File.WriteAllText(
            projectFile,
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n</Project>\n");

        PackageInstaller.EnsurePackage(directory.Root, "Laranet.Permission", "0.4.10");

        Assert.Contains("<ItemGroup>", File.ReadAllText(projectFile));
        Assert.Contains("Include=\"Laranet.Permission\"", File.ReadAllText(projectFile));
    }

    [Fact]
    public void InstallPermission_ShouldExposeHelpWithMigrationOption()
    {
        var result = Run("install:permission", "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("--migration", result.Output, StringComparison.Ordinal);
        Assert.Contains("--dry-run", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void InstallPermission_ShouldDryRunWithoutWriting()
    {
        using var directory = new TemporaryDirectory();
        CreateIdentityProject(directory);

        var result = Run("install:permission", "--output", directory.Root, "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("PermissionConfig.cs", result.Output);
        Assert.Contains("would add      PackageReference Laranet.Permission", result.Output);
        Assert.False(File.Exists(directory.GetPath("Config", "PermissionConfig.cs")));
        Assert.False(File.Exists(directory.GetPath("docs", "PERMISSION.md")));
        Assert.DoesNotContain("Laranet.Permission", File.ReadAllText(directory.GetPath("App.csproj")));
    }

    [Fact]
    public void InstallPermission_ShouldGenerateFilesAndPackageIdempotently()
    {
        using var directory = new TemporaryDirectory();
        CreateIdentityProject(directory);

        var first = Run("install:permission", "--output", directory.Root);
        var second = Run("install:permission", "--output", directory.Root);

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(0, second.ExitCode);

        var config = File.ReadAllText(directory.GetPath("Config", "PermissionConfig.cs"));
        Assert.Contains("AddLaranetPermissions<AppDbContext>()", config);
        Assert.Contains("AddPermissionConfiguration", config);

        var docs = File.ReadAllText(directory.GetPath("docs", "PERMISSION.md"));
        Assert.Contains("ApplyLaranetPermissions()", docs);
        Assert.Contains("[Permission(\"users.view\")]", docs);

        var csproj = File.ReadAllText(directory.GetPath("App.csproj"));
        Assert.Equal(
            1,
            csproj.Split("Include=\"Laranet.Permission\"", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void InstallPermission_ShouldProtectEditedFilesUnlessForced()
    {
        using var directory = new TemporaryDirectory();
        CreateIdentityProject(directory);
        Assert.Equal(0, Run("install:permission", "--output", directory.Root).ExitCode);

        var configPath = directory.GetPath("Config", "PermissionConfig.cs");
        File.WriteAllText(configPath, "// custom edit\n");

        var blocked = Run("install:permission", "--output", directory.Root);
        Assert.Equal(1, blocked.ExitCode);
        Assert.Contains("Use --force to overwrite", blocked.Error);
        Assert.Equal("// custom edit\n", File.ReadAllText(configPath));

        var forced = Run("install:permission", "--output", directory.Root, "--force");
        Assert.Equal(0, forced.ExitCode);
        Assert.Contains("AddLaranetPermissions", File.ReadAllText(configPath));
    }

    [Fact]
    public void InstallPermission_ShouldRejectProjectWithoutIdentity()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>\n" +
            "</Project>\n");

        var result = Run("install:permission", "--output", directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("does not reference ASP.NET Core Identity", result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void InstallPermission_ShouldPatchDbContextIdempotently()
    {
        using var directory = new TemporaryDirectory();
        CreateIdentityProject(directory);
        var contextPath = directory.GetPath("DbContexts", "AppDbContext.cs");

        var first = Run("install:permission", "--output", directory.Root);
        var second = Run("install:permission", "--output", directory.Root);

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(0, second.ExitCode);

        var context = File.ReadAllText(contextPath);
        Assert.Contains("IPermissionDbContext", context);
        Assert.Contains("Set<RolePermission>()", context);
        Assert.Contains("Set<UserPermission>()", context);
        Assert.Contains("modelBuilder.ApplyLaranetPermissions();", context);
        Assert.Equal(
            1,
            context.Split("modelBuilder.ApplyLaranetPermissions();", StringSplitOptions.None).Length - 1);
        Assert.Equal(
            1,
            context.Split("using Laranet.Permission;", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void InstallPermission_ShouldGenerateEditableEndpointsStack()
    {
        using var directory = new TemporaryDirectory();
        CreateIdentityProject(directory);

        var result = Run("install:permission", "--output", directory.Root, "--endpoints");

        Assert.Equal(0, result.ExitCode);

        // The stack lives in the application so the developer can edit it; nothing
        // is delegated to the package's endpoint mapping.
        Assert.False(File.Exists(directory.GetPath("Routes", "PermissionEndpoints.cs")));

        var roleController = File.ReadAllText(
            directory.GetPath("App", "Http", "Controllers", "RoleController.cs"));
        Assert.Contains("[Route(\"api/[controller]\")]", roleController);
        Assert.Contains("IRoleService roles", roleController);

        var webController = File.ReadAllText(
            directory.GetPath("App", "Http", "Controllers", "RolesController.cs"));
        Assert.Contains("[HttpGet(\"/roles\")]", webController);

        var service = File.ReadAllText(directory.GetPath("App", "Services", "RoleService.cs"));
        Assert.Contains("IPermissionService", service);

        var repository = File.ReadAllText(
            directory.GetPath("App", "Http", "Repository", "PermissionRepository.cs"));
        Assert.Contains("SaveChangesAsync", repository);

        Assert.True(File.Exists(directory.GetPath("App", "Http", "Contracts", "RoleResource.cs")));
        Assert.True(File.Exists(directory.GetPath("App", "Http", "Requests", "StoreRoleRequest.cs")));
        Assert.True(File.Exists(
            directory.GetPath("App", "Http", "Validations", "StoreRoleRequestValidator.cs")));

        var config = File.ReadAllText(directory.GetPath("Config", "PermissionConfig.cs"));
        Assert.Contains("AddScoped<IRoleService, RoleService>()", config);

        Assert.True(File.Exists(directory.GetPath("Views", "Roles", "Index.cshtml")));
        Assert.True(File.Exists(directory.GetPath("Views", "Roles", "Edit.cshtml")));
        Assert.True(File.Exists(directory.GetPath("Views", "Roles", "Permissions.cshtml")));
        Assert.True(File.Exists(directory.GetPath("Views", "Permissions", "Edit.cshtml")));

        // Users joins the same CRUD pattern when permissions are installed.
        var usersController = File.ReadAllText(
            directory.GetPath("App", "Http", "Controllers", "UsersController.cs"));
        Assert.Contains("[HttpGet(\"/users/create\")]", usersController);
        Assert.Contains("[HttpPost(\"/users/{id}/delete\")]", usersController);
        Assert.Contains("userManager.CreateAsync", usersController);
        Assert.Contains("[HttpGet(\"/users/{id}/roles\")]", usersController);
        Assert.Contains("userManager.AddToRolesAsync", usersController);
        Assert.Contains("cache.Invalidate()", usersController);

        Assert.True(File.Exists(directory.GetPath("Views", "Users", "Create.cshtml")));
        Assert.True(File.Exists(directory.GetPath("Views", "Users", "Edit.cshtml")));
        Assert.True(File.Exists(directory.GetPath("Views", "Users", "Roles.cshtml")));

        var usersIndex = File.ReadAllText(directory.GetPath("Views", "Users", "Index.cshtml"));
        Assert.Contains("data-dialog-open", usersIndex);
        Assert.Contains("row-menu", usersIndex);

        var matrix = File.ReadAllText(directory.GetPath("Views", "Roles", "Permissions.cshtml"));
        Assert.Contains("data-matrix-group", matrix);
        Assert.Contains("data-permission-search", matrix);
        Assert.Contains("data-check-all", matrix);


        var docs = File.ReadAllText(directory.GetPath("docs", "PERMISSION.md"));
        Assert.Contains("Editable CRUD stack", docs);
        Assert.Contains("/roles/{id}", docs);
    }

    private static void CreateIdentityProject(TemporaryDirectory directory)
    {
        File.WriteAllText(
            directory.GetPath("App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>\n" +
            "  <ItemGroup>\n" +
            "    <PackageReference Include=\"Microsoft.AspNetCore.Identity.EntityFrameworkCore\" Version=\"10.0.16\" />\n" +
            "  </ItemGroup>\n" +
            "</Project>\n");

        Directory.CreateDirectory(directory.GetPath("DbContexts"));
        File.WriteAllText(
            directory.GetPath("DbContexts", "AppDbContext.cs"),
            """
            using Microsoft.AspNetCore.Identity;
            using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
            using Microsoft.EntityFrameworkCore;

            namespace Test.App.DbContexts;

            public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
                : IdentityDbContext<IdentityUser, IdentityRole, string>(options)
            {
                protected override void OnModelCreating(ModelBuilder modelBuilder)
                {
                    base.OnModelCreating(modelBuilder);
                }
            }
            """);
    }

    private static CommandResult Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = CliApplication.Execute(args, output, error);

        return new CommandResult(exitCode, output.ToString(), error.ToString());
    }

    private sealed record CommandResult(int ExitCode, string Output, string Error);
}
