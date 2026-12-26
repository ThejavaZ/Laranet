using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class InstallAdminTests
{
    [Fact]
    public void InstallAdmin_ShouldGenerateConfigRoutesAndDocumentationIdempotently()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        var first = Run("install:admin", "--output", directory.Root);
        var second = Run("install:admin", "--output", directory.Root);

        Assert.Equal(0, first.ExitCode);
        Assert.Equal(0, second.ExitCode);
        Assert.True(File.Exists(directory.GetPath("Config", "AdminConfig.cs")));
        Assert.True(File.Exists(directory.GetPath("Routes", "Admin.cs")));
        Assert.True(File.Exists(directory.GetPath("Admin", "README.md")));

        var project = File.ReadAllText(directory.GetPath("App.csproj"));
        Assert.Equal(1, Count(project, "Laranet.Admin\""));
        Assert.Equal(1, Count(project, "Laranet.Admin.AspNetCore\""));
        Assert.Equal(1, Count(project, "Laranet.Admin.EntityFrameworkCore\""));

        var config = File.ReadAllText(directory.GetPath("Config", "AdminConfig.cs"));
        Assert.Contains("AddLaranetAdmin(options => options.UseEfCore<AppDbContext>())", config);
        Assert.Contains("AddRazorPages", config);
    }

    [Fact]
    public void InstallAdmin_ShouldGenerateStandaloneAuthWhenRequested()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        var result = Run("install:admin", "--output", directory.Root, "--standalone-auth");

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(directory.GetPath(
            "Database", "Factories", "AdminAuthenticationDbContextFactory.cs")));
        Assert.Contains(
            "AddLaranetAdminEntityFrameworkCoreAuthentication",
            File.ReadAllText(directory.GetPath("Config", "AdminConfig.cs")));
    }

    [Fact]
    public void InstallAdmin_ShouldDryRunWithoutWritingOrAddingPackages()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        var result = Run("install:admin", "--output", directory.Root, "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("would add", result.Output);
        Assert.False(File.Exists(directory.GetPath("Config", "AdminConfig.cs")));
        Assert.DoesNotContain("Laranet.Admin", File.ReadAllText(directory.GetPath("App.csproj")));
    }

    private static void CreateProject(TemporaryDirectory directory)
    {
        File.WriteAllText(
            directory.GetPath("App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>\n" +
            "</Project>\n");
        Directory.CreateDirectory(directory.GetPath("Database", "DbContexts"));
        File.WriteAllText(
            directory.GetPath("Database", "DbContexts", "AppDbContext.cs"),
            "namespace Test.App.DbContexts;\n" +
            "public sealed class AppDbContext : Microsoft.EntityFrameworkCore.DbContext { }\n");
        Directory.CreateDirectory(directory.GetPath("Config"));
        File.WriteAllText(directory.GetPath("Config", "DatabaseConfig.cs"),
            "services.AddDbContext<AppDbContext>();");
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
