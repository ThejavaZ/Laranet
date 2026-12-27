using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class InstallMailTests
{
    [Fact]
    public void InstallMail_ShouldDryRunWithoutWritingOrPatching()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        var result = Run("install:mail", "--output", directory.Root, "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("would patch appsettings.json: Smtp section", result.Output);
        Assert.Contains("would patch docker-compose.yml: Smtp__Host=mailpit", result.Output);
        Assert.False(File.Exists(directory.GetPath("Config", "MailConfig.cs")));
        Assert.DoesNotContain("\"Smtp\"", File.ReadAllText(directory.GetPath("appsettings.json")));
        Assert.DoesNotContain("Smtp__Host", File.ReadAllText(directory.GetPath("docker-compose.yml")));
    }

    [Fact]
    public void InstallMail_ShouldGenerateConfigAndPatchFilesIdempotently()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        Assert.Equal(0, Run("install:mail", "--output", directory.Root).ExitCode);
        Assert.Equal(0, Run("install:mail", "--output", directory.Root).ExitCode);

        var config = File.ReadAllText(directory.GetPath("Config", "MailConfig.cs"));
        Assert.Contains("AddLaranetMail(configuration)", config);
        Assert.Contains("AddMailConfiguration", config);

        var settings = File.ReadAllText(directory.GetPath("appsettings.json"));
        Assert.Contains("\"Smtp\": {", settings);
        Assert.Contains("\"Host\": \"localhost\"", settings);
        Assert.Contains("\"Port\": \"1025\"", settings);
        Assert.Equal(1, Count(settings, "\"Smtp\""));

        var compose = File.ReadAllText(directory.GetPath("docker-compose.yml"));
        Assert.Contains("Smtp__Host: mailpit", compose);
        Assert.Equal(1, Count(compose, "Smtp__Host"));

        var project = File.ReadAllText(directory.GetPath("Test.App.csproj"));
        Assert.Equal(1, Count(project, "Include=\"Laranet.Mail\""));
        Assert.True(File.Exists(directory.GetPath("docs", "MAIL.md")));
    }

    [Fact]
    public void InstallMail_ShouldPreserveExistingSmtpSettingsAndEditedFiles()
    {
        using var directory = new TemporaryDirectory();
        CreateProject(directory);

        Assert.Equal(0, Run("install:mail", "--output", directory.Root).ExitCode);

        File.WriteAllText(directory.GetPath("appsettings.json"),
            "{\n  \"Smtp\": { \"Host\": \"smtp.corporate.local\", \"Port\": \"587\" }\n}\n");
        File.WriteAllText(directory.GetPath("Config", "MailConfig.cs"), "// custom edit\n");

        var blocked = Run("install:mail", "--output", directory.Root);
        Assert.Equal(1, blocked.ExitCode);
        Assert.Contains("Use --force to overwrite", blocked.Error);

        var forced = Run("install:mail", "--output", directory.Root, "--force");
        Assert.Equal(0, forced.ExitCode);
        Assert.Contains("smtp.corporate.local", File.ReadAllText(directory.GetPath("appsettings.json")));
        Assert.Contains("AddMailConfiguration", File.ReadAllText(directory.GetPath("Config", "MailConfig.cs")));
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
            directory.GetPath("docker-compose.yml"),
            "services:\n  mailpit:\n    image: axllent/mailpit\n  app:\n    environment:\n      ASPNETCORE_URLS: http://+:8080\n    depends_on:\n      mailpit:\n        condition: service_healthy\n");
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
