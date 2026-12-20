using System.Text.Json;
using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class DoctorTests
{
    [Fact]
    public void Doctor_ShouldReportCleanProject()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("Clean.csproj"),
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        var result = Run("doctor", "--path", directory.Root);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("No diagnostics found", result.Output);
    }

    [Fact]
    public void Doctor_ShouldReportCircularProjectReferences()
    {
        using var directory = new TemporaryDirectory();
        var first = directory.GetPath("First");
        var second = directory.GetPath("Second");
        Directory.CreateDirectory(first);
        Directory.CreateDirectory(second);
        File.WriteAllText(
            directory.GetPath("First", "First.csproj"),
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup><ProjectReference Include="../Second/Second.csproj" /></ItemGroup>
            </Project>
            """);
        File.WriteAllText(
            directory.GetPath("Second", "Second.csproj"),
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup><ProjectReference Include="../First/First.csproj" /></ItemGroup>
            </Project>
            """);

        var result = Run("doctor", "--path", directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("LARANET002", result.Output);
        Assert.Contains("Circular project reference", result.Output);
    }

    [Fact]
    public void Doctor_ShouldReportMissingProjectReferences()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("Broken.csproj"),
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
              <ItemGroup><ProjectReference Include="Missing/Missing.csproj" /></ItemGroup>
            </Project>
            """);

        var result = Run("doctor", "--path", directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("LARANET001", result.Output);
        Assert.Contains("does not exist", result.Output);
    }

    [Fact]
    public void Doctor_ShouldReportUnsupportedVersions()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("Legacy.csproj"),
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup><TargetFramework>net9.0</TargetFramework></PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Laranet.Data" Version="1.0.0" />
                <PackageReference Include="Microsoft.EntityFrameworkCore" Version="9.0.0" />
              </ItemGroup>
            </Project>
            """);

        var result = Run("doctor", "--path", directory.Root, "--json");
        using var document = JsonDocument.Parse(result.Output);
        var codes = document.RootElement
            .GetProperty("diagnostics")
            .EnumerateArray()
            .Select(diagnostic => diagnostic.GetProperty("code").GetString())
            .ToArray();

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("LARANET003", codes);
        Assert.Contains("LARANET004", codes);
        Assert.Contains("LARANET005", codes);
    }

    [Fact]
    public void Doctor_ShouldReportDuplicateTopLevelTypes()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("One.cs"),
            "namespace Sample;\npublic sealed class Duplicate;\n");
        File.WriteAllText(
            directory.GetPath("Two.cs"),
            "namespace Sample;\npublic sealed class Duplicate;\n");

        var result = Run("doctor", "--path", directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("LARANET006", result.Output);
        Assert.Contains("Duplicate", result.Output);
    }

    [Fact]
    public void Doctor_ShouldEnableHeuristicsAndStrictWarnings()
    {
        using var directory = new TemporaryDirectory();
        Directory.CreateDirectory(directory.GetPath("Models"));
        Directory.CreateDirectory(directory.GetPath("Controllers"));
        Directory.CreateDirectory(directory.GetPath("Contracts"));
        File.WriteAllText(
            directory.GetPath("Models", "Product.cs"),
            "namespace Sample.Models;\npublic sealed class Product;\n");
        File.WriteAllText(
            directory.GetPath("Contracts", "ProductRequest.cs"),
            """
            namespace Sample.Contracts;
            public sealed class ProductRequest
            {
                public Product Product { get; init; }
            }
            """);
        File.WriteAllText(
            directory.GetPath("Controllers", "ProductsController.cs"),
            """
            using Microsoft.EntityFrameworkCore;
            public sealed class ProductsController(DbContext context) { }
            """);
        File.WriteAllText(
            directory.GetPath("Program.cs"),
            """
            app.MapGet("/products", async (CatalogDbContext db) =>
                await db.Products.ToListAsync());
            """);

        var result = Run(
            "doctor",
            "--path",
            directory.Root,
            "--check-pagination",
            "--check-controller-dbcontext",
            "--check-dto-entities",
            "--strict");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("LARANET007", result.Output);
        Assert.Contains("LARANET008", result.Output);
        Assert.Contains("LARANET009", result.Output);
        Assert.Contains("warning", result.Output);
    }

    [Fact]
    public void Doctor_ShouldReturnWarningsWithoutFailingByDefault()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("Program.cs"),
            "app.MapGet(\"/items\", () => items.ToList());\n");

        var result = Run("doctor", "--path", directory.Root, "--check-pagination");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("warning LARANET007", result.Output);
    }

    [Fact]
    public void Doctor_ShouldReportMissingConnectionStringAndSecret()
    {
        using var directory = new TemporaryDirectory();
        CreateConfiguredProject(directory.Root, string.Empty, string.Empty);

        var result = Run("doctor", "--path", directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("LARANET010", result.Output, StringComparison.Ordinal);
        Assert.Contains("LARANET011", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("LARANET013", result.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("LARANET014", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Doctor_ShouldAcceptConfigurationFromAppsettings()
    {
        using var directory = new TemporaryDirectory();
        CreateConfiguredProject(
            directory.Root,
            "Data Source=Database/App.db",
            "a-secret-with-at-least-32-characters-1234");

        var result = Run("doctor", "--path", directory.Root);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("No diagnostics found", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Doctor_ShouldReportSeedPassword_WhenSeedingIsEnabled()
    {
        using var directory = new TemporaryDirectory();
        CreateConfiguredProject(
            directory.Root,
            "Data Source=Database/App.db",
            "a-secret-with-at-least-32-characters-1234",
            seedOnStartup: true);

        var result = Run("doctor", "--path", directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("LARANET012", result.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void Doctor_ShouldReturnWarningsOnlyUnlessStrict()
    {
        using var directory = new TemporaryDirectory();
        CreateConfiguredProject(
            directory.Root,
            "Data Source=Database/App.db",
            "a-secret-with-at-least-32-characters-1234",
            secretsId: null);

        var normal = Run("doctor", "--path", directory.Root);
        Assert.Equal(0, normal.ExitCode);
        Assert.Contains("warning LARANET013", normal.Output, StringComparison.Ordinal);

        var strict = Run("doctor", "--path", directory.Root, "--strict");
        Assert.Equal(1, strict.ExitCode);
    }

    private static void CreateConfiguredProject(
        string root,
        string connectionString,
        string secret,
        bool seedOnStartup = false,
        string? secretsId = "test-secrets-id",
        string efVersion = "10.0.16")
    {
        var secretsElement = secretsId is null
            ? string.Empty
            : $"<UserSecretsId>{secretsId}</UserSecretsId>";

        File.WriteAllText(
            Path.Combine(root, "App.csproj"),
            $$"""
            <Project Sdk="Microsoft.NET.Sdk.Web">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                {{secretsElement}}
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Microsoft.EntityFrameworkCore" Version="{{efVersion}}" />
              </ItemGroup>
            </Project>
            """);

        Directory.CreateDirectory(Path.Combine(root, "Config"));
        File.WriteAllText(
            Path.Combine(root, "Config", "DatabaseConfig.cs"),
            "namespace App.Config;\n");

        File.WriteAllText(
            Path.Combine(root, "appsettings.json"),
            $$"""
            {
              "ConnectionStrings": { "DefaultConnection": "{{connectionString}}" },
              "Database": { "SeedOnStartup": {{seedOnStartup.ToString().ToLowerInvariant()}} },
              "Auth": { "Issuer": "App", "Secret": "{{secret}}" }
            }
            """);

        Directory.CreateDirectory(Path.Combine(root, ".config"));
        File.WriteAllText(
            Path.Combine(root, ".config", "dotnet-tools.json"),
            $$"""
            {
              "version": 1,
              "isRoot": true,
              "tools": {
                "dotnet-ef": { "version": "{{efVersion}}", "commands": [ "dotnet-ef" ] }
              }
            }
            """);

        Directory.CreateDirectory(Path.Combine(root, "Database"));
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
