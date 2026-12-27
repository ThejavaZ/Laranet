using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class EnumAndMailGenerationTests
{
    [Fact]
    public void MakeEnum_ShouldGenerateEnumWithValues()
    {
        using var directory = new TemporaryDirectory();
        CreateLaranetLayout(directory);

        var result = Run(
            "make:enum", "OrderStatus",
            "--values", "Pending,Paid,Shipped",
            "--output", directory.Root,
            "--namespace", "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(directory.GetPath("App", "Enums", "OrderStatus.cs"));
        Assert.Contains("namespace Test.App.App.Enums;", content);
        Assert.Contains("public enum OrderStatus : int", content);
        Assert.Contains("    Pending,", content);
        Assert.Contains("    Paid,", content);
        Assert.Contains("    Shipped", content);
        Assert.DoesNotContain("{{", content);
    }

    [Fact]
    public void MakeEnum_ShouldHonourTypeAndFlags()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:enum", "Permissions",
            "--values", "Read,Write",
            "--type", "string",
            "--flags",
            "--output", directory.Root,
            "--namespace", "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(directory.GetPath("Enums", "Permissions.cs"));
        Assert.Contains("using System;", content);
        Assert.Contains("[Flags]", content);
        Assert.Contains("public enum Permissions : string", content);
    }

    [Fact]
    public void MakeEnum_ShouldRejectInvalidValuesAndTypes()
    {
        using var directory = new TemporaryDirectory();

        var invalidMember = Run(
            "make:enum", "Status", "--values", "1Bad",
            "--output", directory.Root, "--namespace", "Test.App");
        Assert.Equal(1, invalidMember.ExitCode);
        Assert.Contains("not a valid enum member", invalidMember.Error);

        var invalidType = Run(
            "make:enum", "Status", "--type", "decimal",
            "--output", directory.Root, "--namespace", "Test.App");
        Assert.Equal(1, invalidType.ExitCode);
        Assert.Contains("enum type must be one of", invalidType.Error);
    }

    [Fact]
    public void MakeMail_ShouldGenerateMailableFromFields()
    {
        using var directory = new TemporaryDirectory();
        CreateLaranetLayout(directory);

        var result = Run(
            "make:mail", "Welcome",
            "--fields", "Name:string,Link:string",
            "--output", directory.Root,
            "--namespace", "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(directory.GetPath("App", "Mail", "WelcomeMail.cs"));
        Assert.Contains("using Laranet.Mail;", content);
        Assert.Contains("namespace Test.App.App.Mail;", content);
        Assert.Contains("public sealed record WelcomeMail(string To, string Name, string Link) : IMailable", content);
        Assert.Contains("public string Subject => \"Welcome\";", content);
        Assert.Contains("TextBody", content);
        Assert.Contains("HtmlBody", content);
        Assert.Contains("$\"Name: {Name}\\nLink: {Link}\"", content);
        Assert.DoesNotContain("{{", content);
    }

    [Fact]
    public void MakeMail_ShouldGenerateRazorViewWhenRequested()
    {
        using var directory = new TemporaryDirectory();
        CreateLaranetLayout(directory);

        var result = Run(
            "make:mail", "Welcome",
            "--fields", "Name:string,Link:string",
            "--view",
            "--output", directory.Root,
            "--namespace", "Test.App");

        Assert.Equal(0, result.ExitCode);

        var mailable = File.ReadAllText(directory.GetPath("App", "Mail", "WelcomeMail.cs"));
        Assert.Contains("public string? ViewName => \"Welcome\";", mailable);
        Assert.Contains("public string? HtmlBody => null;", mailable);

        var view = File.ReadAllText(directory.GetPath("Views", "Mail", "Welcome.cshtml"));
        Assert.Contains("@model Test.App.App.Mail.WelcomeMail", view);
        Assert.Contains("<strong>Name:</strong> @Model.Name", view);
        Assert.Contains("<strong>Link:</strong> @Model.Link", view);
        Assert.DoesNotContain("{{", view);
    }

    [Fact]
    public void MakeMail_ShouldRejectFieldNamedTo()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:mail", "Welcome",
            "--fields", "To:string",
            "--output", directory.Root,
            "--namespace", "Test.App");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("cannot be named 'To'", result.Error);
    }

    [Fact]
    public void MakeComponent_ShouldGenerateSharedPartial()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:component", "ConfirmDialog",
            "--output", directory.Root,
            "--namespace", "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(directory.GetPath(
            "Views", "Shared", "Components", "_ConfirmDialog.cshtml"));
        Assert.Contains("data-component=\"ConfirmDialog\"", content);
        Assert.Contains("STUB", content);
        Assert.DoesNotContain("{{", content);
    }

    private static void CreateLaranetLayout(TemporaryDirectory directory)
    {
        Directory.CreateDirectory(directory.GetPath("Config"));
        Directory.CreateDirectory(directory.GetPath("App"));
        File.WriteAllText(directory.GetPath("Config", "DatabaseConfig.cs"), string.Empty);
        File.WriteAllText(directory.GetPath("Test.App.csproj"), "<Project />");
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
