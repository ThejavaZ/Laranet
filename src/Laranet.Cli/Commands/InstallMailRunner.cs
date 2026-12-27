using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>laranet install:mail</c> idempotently.
/// </summary>
internal static class InstallMailRunner
{
    private const string MailPackage = "Laranet.Mail";

    public static int Run(
        ParseResult parseResult,
        Option<string> outputOption,
        Option<string?> namespaceOption,
        Option<bool> forceOption,
        Option<bool> dryRunOption,
        TextWriter output,
        TextWriter error)
    {
        return CliGuard.Run(
            () => Execute(parseResult, outputOption, namespaceOption, forceOption, dryRunOption, output, error),
            error);
    }

    private static int Execute(
        ParseResult parseResult,
        Option<string> outputOption,
        Option<string?> namespaceOption,
        Option<bool> forceOption,
        Option<bool> dryRunOption,
        TextWriter output,
        TextWriter error)
    {
        var outputDirectory = Path.GetFullPath(parseResult.GetValue(outputOption) ?? ".");
        var (_, projectDirectory, _) = InstallerSupport.RequireNet10Project(outputDirectory);
        var baseNamespace = NamespaceResolver.Resolve(
            outputDirectory,
            parseResult.GetValue(namespaceOption));
        var force = parseResult.GetValue(forceOption);
        var dryRun = parseResult.GetValue(dryRunOption);
        var version = LaranetVersion.Current;
        var hasResetLinkSender = File.Exists(Path.Combine(
            outputDirectory, "App", "Services", "Interfaces", "IResetLinkSender.cs"));
        var resetLinkUsings = hasResetLinkSender
            ? "using Microsoft.Extensions.DependencyInjection.Extensions;\n" +
              $"using {baseNamespace}.Services;\n" +
              $"using {baseNamespace}.Services.Interfaces;\n\n"
            : string.Empty;
        var resetLinkRegistration = hasResetLinkSender
            ? "\n            services.Replace(ServiceDescriptor.Scoped<IResetLinkSender, MailResetLinkSender>());\n"
            : string.Empty;
        var resetLinkDoc = hasResetLinkSender
            ? "\n                    Password reset links from `/forgot-password` are delivered " +
              "through `IMailer` via `MailResetLinkSender`.\n"
            : string.Empty;

        var files = new List<GeneratedFile>
        {
            new(
                Path.Combine(outputDirectory, "Config", "MailConfig.cs"),
                $$"""
                    {{resetLinkUsings}}namespace {{baseNamespace}}.Config;

                    /// <summary>
                    /// Registers Laranet.Mail using the <c>Smtp</c> configuration section.
                    /// Call <c>builder.Services.AddMailConfiguration(builder.Configuration);</c>
                    /// once in Program.cs.
                    /// </summary>
                    public static class MailConfig
                    {
                        /// <summary>Adds <c>IMailer</c> and SMTP options.</summary>
                        public static IServiceCollection AddMailConfiguration(
                            this IServiceCollection services,
                            IConfiguration configuration)
                        {
                            services.AddLaranetMail(configuration);
                    {{resetLinkRegistration}}
                            return services;
                        }
                    }
                    """),
            new(
                Path.Combine(outputDirectory, "docs", "MAIL.md"),
                $$"""
                    # Laranet Mail

                    `install:mail` added `{{MailPackage}} {{version}}`,
                    `Config/MailConfig.cs`, and Mailpit defaults in `appsettings.json`
                    (`Smtp:Host=localhost`, `Smtp:Port=1025`). The `app` service in
                    `docker-compose.yml` points to `Smtp__Host=mailpit` when Compose is used.
                    {{resetLinkDoc}}
                    ## Next steps

                    1. Add `builder.Services.AddMailConfiguration(builder.Configuration);` once in Program.cs.
                    2. Generate a mailable: `laranet make:mail Welcome --fields "Name:string,Link:string"`.
                    3. Inject `IMailer` and send (add `--view` to generate a Razor HTML template):

                       ```csharp
                       await mailer.SendAsync(new WelcomeMail("user@example.com", "Javier", "/welcome"), ct);
                       ```

                    ## View sent messages

                    The flagship template already registers MVC/Razor views for `make:mail --view`.

                    Start the development stack with `docker compose --profile full up --build`
                    and open the Mailpit UI at http://localhost:8025.
                    SMTP settings are validated only when sending, never at startup.
                    """),
        };

        if (hasResetLinkSender)
        {
            files.Add(new GeneratedFile(
                Path.Combine(outputDirectory, "App", "Services", "MailResetLinkSender.cs"),
                TemplateRenderer.Render(
                    TemplateResources.Installer("MailResetLinkSender"),
                    ("{{Namespace}}", baseNamespace))));
        }

        var result = InstallerSupport.WriteFiles(
            "Mail",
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
            [MailPackage],
            version,
            output,
            dryRun);

        InstallerConfigPatchers.PatchAppSettings(
            projectDirectory,
            "Smtp",
            [
                ("Host", "localhost"),
                ("Port", "1025"),
                ("From", $"no-reply@{baseNamespace}.local"),
            ],
            dryRun,
            output);

        var composeFile = InstallerConfigPatchers.FindComposeFile(outputDirectory)
            ?? InstallerConfigPatchers.FindComposeFile(projectDirectory);

        if (composeFile is not null)
        {
            InstallerConfigPatchers.PatchComposeAppEnvironment(
                composeFile,
                "Smtp__Host",
                "mailpit",
                dryRun,
                output);
        }
        else if (!dryRun)
        {
            CliStyle.WriteWarning(output, "No docker-compose.yml found; configure Smtp:Host manually for your SMTP server.");
        }

        if (dryRun)
        {
            return 0;
        }

        CliStyle.WriteSuccess(output, "Mail integration installed.");
        CliStyle.WriteNextStep(
            output,
            "Add builder.Services.AddMailConfiguration(builder.Configuration); to Program.cs, " +
            "then run `laranet make:mail <Name>` and view messages at http://localhost:8025.");

        return 0;
    }
}
