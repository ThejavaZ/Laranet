using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class InstallMultiTenancyTests
{
    [Fact]
    public void InstallMultiTenancy_ShouldGenerateCrudAndPatchFilesIdempotently()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        Assert.Equal(0, Run("install:multitenancy", "--output", directory.Root).ExitCode);
        Assert.Equal(0, Run("install:multitenancy", "--output", directory.Root).ExitCode);

        var config = File.ReadAllText(directory.GetPath("Config", "MultiTenancyConfig.cs"));
        Assert.Contains("AddLaranetMultiTenancy(configuration)", config);
        Assert.Contains("AddLaranetMultiTenancyEntityFrameworkCore<AppDbContext>()", config);

        var context = File.ReadAllText(directory.GetPath("Database", "DbContexts", "AppDbContext.cs"));
        Assert.Contains("ITenantDbContext", context);
        Assert.Contains("DbSet<Tenant> Tenants => Set<Tenant>();", context);
        Assert.Contains("modelBuilder.ApplyLaranetMultiTenancy(_tenantContextAccessor);", context);
        Assert.Contains("EmptyTenantContextAccessor.Instance", context);
        Assert.Equal(1, Count(context, "ITenantDbContext"));

        var program = File.ReadAllText(directory.GetPath("Program.cs"));
        Assert.Equal(1, Count(program, "AddMultiTenancyConfiguration"));

        var middleware = File.ReadAllText(directory.GetPath("Config", "MiddlewareConfig.cs"));
        Assert.Equal(1, Count(middleware, "app.UseMiddleware<TenantResolutionMiddleware>();"));

        var settings = File.ReadAllText(directory.GetPath("appsettings.json"));
        Assert.Contains("\"MultiTenancy\": {", settings);
        Assert.Contains("\"TenantClaimType\": \"TenantId\"", settings);
        Assert.Contains("\"IdentityScope\": \"Shared\"", settings);
        Assert.Equal(1, Count(settings, "\"MultiTenancy\""));

        var project = File.ReadAllText(directory.GetPath("Test.App.csproj"));
        Assert.Equal(1, Count(project, "Include=\"Laranet.MultiTenancy\""));
        Assert.Equal(1, Count(project, "Include=\"Laranet.MultiTenancy.EntityFrameworkCore\""));

        Assert.True(File.Exists(directory.GetPath("docs", "MULTITENANCY.md")));
        Assert.True(File.Exists(directory.GetPath("App", "Http", "Controllers", "TenantController.cs")));
        Assert.True(File.Exists(directory.GetPath("App", "Http", "Controllers", "TenantsController.cs")));
        Assert.True(File.Exists(directory.GetPath("Views", "Tenants", "Index.cshtml")));
        Assert.True(File.Exists(directory.GetPath("Views", "Tenants", "Edit.cshtml")));
    }

    [Fact]
    public void InstallMultiTenancy_ShouldHonorOptionsAndDryRun()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        var dryRun = Run(
            "install:multitenancy", "--output", directory.Root,
            "--identity-scope", "PerTenant", "--require-tenant", "--dry-run");

        Assert.Equal(0, dryRun.ExitCode);
        Assert.Contains("would patch", dryRun.Output);
        Assert.False(File.Exists(directory.GetPath("Config", "MultiTenancyConfig.cs")));
        Assert.DoesNotContain("ITenantDbContext",
            File.ReadAllText(directory.GetPath("Database", "DbContexts", "AppDbContext.cs")));

        var result = Run(
            "install:multitenancy", "--output", directory.Root,
            "--identity-scope", "PerTenant", "--require-tenant");

        Assert.Equal(0, result.ExitCode);
        var settings = File.ReadAllText(directory.GetPath("appsettings.json"));
        Assert.Contains("\"RequireTenant\": \"true\"", settings);
        Assert.Contains("\"IdentityScope\": \"PerTenant\"", settings);
        Assert.Contains("PerTenant", File.ReadAllText(directory.GetPath("docs", "MULTITENANCY.md")));
    }

    [Fact]
    public void InstallMultiTenancy_ShouldProtectEditedFilesAndSupportForce()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        Assert.Equal(0, Run("install:multitenancy", "--output", directory.Root).ExitCode);

        File.WriteAllText(directory.GetPath("App", "Http", "Controllers", "TenantController.cs"),
            "// custom edit\n");

        var blocked = Run("install:multitenancy", "--output", directory.Root);
        Assert.Equal(1, blocked.ExitCode);
        Assert.Contains("Use --force to overwrite", blocked.Error);

        Assert.Equal(0, Run("install:multitenancy", "--output", directory.Root, "--force").ExitCode);
        Assert.Contains("TenantController",
            File.ReadAllText(directory.GetPath("App", "Http", "Controllers", "TenantController.cs")));
    }

    private static void CreateProject(TemporaryDirectory directory)
    {
        File.WriteAllText(
            directory.GetPath("Test.App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>\n" +
            "</Project>\n");
        File.WriteAllText(
            directory.GetPath("appsettings.json"),
            "{\n  \"Application\": { \"Name\": \"Test.App\" },\n  \"AllowedHosts\": \"*\"\n}\n");
        File.WriteAllText(
            directory.GetPath("Program.cs"),
            "using Test.App.Config;\n\n" +
            "var builder = WebApplication.CreateBuilder(args);\n" +
            "builder.Services.AddDatabaseConfiguration(builder.Configuration);\n\n" +
            "var app = builder.Build();\n" +
            "app.UseMiddlewareConfiguration();\n" +
            "app.Run();\n");
        Directory.CreateDirectory(directory.GetPath("Config"));
        File.WriteAllText(
            directory.GetPath("Config", "MiddlewareConfig.cs"),
            "namespace Test.App.Config;\n\n" +
            "public static class MiddlewareConfig\n{\n" +
            "    public static WebApplication UseMiddlewareConfiguration(this WebApplication app)\n" +
            "    {\n" +
            "        app.UseAuthentication();\n" +
            "        app.UseAuthorization();\n" +
            "        return app;\n" +
            "    }\n" +
            "}\n");
        Directory.CreateDirectory(directory.GetPath("Database", "DbContexts"));
        File.WriteAllText(
            directory.GetPath("Database", "DbContexts", "AppDbContext.cs"),
            "using Microsoft.EntityFrameworkCore;\n\n" +
            "namespace Test.App.DbContexts;\n\n" +
            "public sealed partial class AppDbContext : IdentityDbContext<User, IdentityRole, string>\n" +
            "{\n" +
            "    public AppDbContext(DbContextOptions<AppDbContext> options)\n" +
            "        : base(options)\n" +
            "    {\n" +
            "    }\n\n" +
            "    protected override void OnModelCreating(ModelBuilder modelBuilder)\n" +
            "    {\n" +
            "        base.OnModelCreating(modelBuilder);\n" +
            "        modelBuilder.ApplySoftDeleteQueryFilters();\n" +
            "    }\n" +
            "}\n");
    }

    private static int Count(string value, string token) =>
        value.Split(token, StringSplitOptions.None).Length - 1;

    private static CommandResult Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var exitCode = CliApplication.Execute(args, output, error);

        return new CommandResult(exitCode, output.ToString(), error.ToString());
    }

    private sealed record CommandResult(int ExitCode, string Output, string Error);
}
