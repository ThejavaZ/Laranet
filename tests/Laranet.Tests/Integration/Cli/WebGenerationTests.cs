using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class WebGenerationTests
{
    [Fact]
    public void MakePage_ShouldGenerateRazorPageWithDerivedRoute()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:page",
            "Products/Index",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var path = Path.Combine(directory.Root, "Pages", "Products", "Index.cshtml");
        Assert.True(File.Exists(path), path);

        var content = File.ReadAllText(path);
        Assert.Contains("@page", content, StringComparison.Ordinal);
        Assert.Contains("Index", content, StringComparison.Ordinal);
        Assert.Contains("/Products/Index", content, StringComparison.Ordinal);
        Assert.Contains("Test.App", content, StringComparison.Ordinal);
        Assert.Contains("STUB", content, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeView_ShouldGenerateStandaloneView()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:view",
            "Shared/Empty",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var path = Path.Combine(directory.Root, "Views", "Shared", "Empty.cshtml");
        Assert.True(File.Exists(path), path);

        var content = File.ReadAllText(path);
        Assert.Contains("Empty", content, StringComparison.Ordinal);
        Assert.Contains("Test.App", content, StringComparison.Ordinal);
        Assert.Contains("STUB", content, StringComparison.Ordinal);
        Assert.DoesNotContain("@page", content, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeRequest_ShouldGenerateDtoAndValidatorFromFields()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:request",
            "StoreProduct",
            "--fields",
            "Name:string,Email:string,Price:decimal",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var request = File.ReadAllText(
            Path.Combine(directory.Root, "App", "Http", "Requests", "StoreProductRequest.cs"));
        var validator = File.ReadAllText(
            Path.Combine(
                directory.Root,
                "App",
                "Http",
                "Validations",
                "StoreProductRequestValidator.cs"));

        Assert.Contains("namespace Test.App.App.Http.Requests;", request, StringComparison.Ordinal);
        Assert.Contains("public sealed record StoreProductRequest", request, StringComparison.Ordinal);
        Assert.Contains("[Required]", request, StringComparison.Ordinal);
        Assert.Contains("public decimal Price { get; init; }", request, StringComparison.Ordinal);

        Assert.Contains(
            "namespace Test.App.App.Http.Validations;",
            validator,
            StringComparison.Ordinal);
        Assert.Contains(
            "public sealed class StoreProductRequestValidator : AbstractValidator<StoreProductRequest>",
            validator,
            StringComparison.Ordinal);
        Assert.Contains(".NotEmpty()", validator, StringComparison.Ordinal);
        Assert.Contains(".EmailAddress()", validator, StringComparison.Ordinal);
        Assert.Contains(".MaximumLength(100)", validator, StringComparison.Ordinal);
    }

    [Fact]
    public void MakeRequest_ShouldUseDefaultField_WhenFieldsAreOmitted()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:request",
            "UpdateProduct",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var request = File.ReadAllText(
            Path.Combine(directory.Root, "App", "Http", "Requests", "UpdateProductRequest.cs"));

        Assert.Contains("public string Name { get; init; } = string.Empty;", request, StringComparison.Ordinal);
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
