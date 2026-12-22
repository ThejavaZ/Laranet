using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class EntityGenerationTests
{
    [Fact]
    public void MakeEntity_ShouldGeneratePersistedObject_InLaranetProject()
    {
        using var directory = new TemporaryDirectory();
        CreateLaranetProject(directory.Root);

        var result = Run(
            "make:entity",
            "Product",
            "--fields",
            "Title:string,Price:decimal",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var entity = File.ReadAllText(
            Path.Combine(directory.Root, "App", "Models", "Product.cs"));
        var configuration = File.ReadAllText(
            Path.Combine(
                directory.Root,
                "Database",
                "Configurations",
                "ProductConfiguration.cs"));
        var dbSet = File.ReadAllText(
            Path.Combine(directory.Root, "Database", "DbSets", "ProductDbSet.cs"));

        Assert.Contains("using Test.App.Common;", entity, StringComparison.Ordinal);
        Assert.Contains("public sealed class Product : Entity", entity, StringComparison.Ordinal);
        Assert.Contains("public string Title { get; set; }", entity, StringComparison.Ordinal);
        Assert.Contains("public decimal Price { get; set; }", entity, StringComparison.Ordinal);
        Assert.DoesNotContain("public int Id { get; set; }", entity, StringComparison.Ordinal);
        Assert.DoesNotContain(";;", entity, StringComparison.Ordinal);

        Assert.Contains("ToTable(\"Products\")", configuration, StringComparison.Ordinal);
        Assert.Contains("HasIndex(entity => entity.UUID)", configuration, StringComparison.Ordinal);
        Assert.Contains(
            "builder.Property(entity => entity.Title).HasMaxLength(255);\n    }",
            configuration,
            StringComparison.Ordinal);

        Assert.Contains("namespace Test.App.DbContexts;", dbSet, StringComparison.Ordinal);
        Assert.Contains("DbSet<Product> Products => Set<Product>()", dbSet, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeEntity_ShouldGenerateStandaloneObject_InOtherProjects()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            Path.Combine(directory.Root, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup>" +
            "<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");

        var result = Run(
            "make:entity",
            "Product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var entity = File.ReadAllText(Path.Combine(directory.Root, "Models", "Product.cs"));
        Assert.Contains("public sealed class Product", entity, StringComparison.Ordinal);
        Assert.Contains("public int Id { get; set; }", entity, StringComparison.Ordinal);
        Assert.Contains("public bool IsDeleted { get; set; }", entity, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(directory.Root, "Database", "DbSets", "ProductDbSet.cs")));
    }

    [Fact]
    public void MakeEntity_ShouldHaveShortAlias()
    {
        var result = Run("me", "--help");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Generates a persisted entity", result.Output, StringComparison.Ordinal);
    }

    private static void CreateLaranetProject(string root)
    {
        File.WriteAllText(
            Path.Combine(root, "App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><PropertyGroup>" +
            "<TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
        Directory.CreateDirectory(Path.Combine(root, "Config"));
        File.WriteAllText(Path.Combine(root, "Config", "DatabaseConfig.cs"), "namespace App.Config;\n");
        Directory.CreateDirectory(Path.Combine(root, "App"));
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
