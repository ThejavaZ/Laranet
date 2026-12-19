using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>admin:user</c> from parsed command-line input.
/// </summary>
internal static class AdminUserRunner
{
    public static int Run(
        ParseResult parseResult,
        AdminUserArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        try
        {
            var interaction = parseResult.GetValue(arguments.Interactive)
                ? new ConsoleInteraction(input, output)
                : null;

            var name = InputResolver.ResolveName(
                parseResult,
                arguments.Name,
                interaction,
                fallback: "AdminUser");
            var outputDirectory = Path.GetFullPath(
                parseResult.GetValue(arguments.Output) ?? ".");

            var baseNamespace = InputResolver.ResolveNamespace(
                parseResult,
                arguments.Namespace,
                interaction,
                outputDirectory);

            // Validate admin package
            AdminPackageValidator.ValidateAdminPackage(outputDirectory);

            var seederName = NameNormalizer.EnsureSuffix(name, "Seeder");
            var target = GeneratorSupport.ResolveTarget(
                context: new GenerationContext(
                    name,
                    baseNamespace,
                    outputDirectory,
                    parseResult.GetValue(arguments.Flat),
                    TemplateCatalog.Discover(outputDirectory)),
                "Seeders");

            var content = $$"""
                using Laranet.Admin.AspNetCore;
                using Microsoft.Extensions.Configuration;

                namespace {{target.Namespace}};

                /// <summary>
                    /// Seeds an administrator using credentials from configuration
                    /// or environment variables.
                /// </summary>
                public static class {{seederName}}
                {
                    public static async Task SeedAsync(
                        IServiceProvider services,
                        CancellationToken cancellationToken = default)
                    {
                        var store = services.GetRequiredService<IAdminUserStore>();
                        var passwordHasher = services.GetRequiredService<IAdminPasswordHasher>();
                        var configuration = services.GetRequiredService<IConfiguration>();

                        var userName = configuration["Admin:User"]
                            ?? Environment.GetEnvironmentVariable("ADMIN_USER")
                            ?? throw new InvalidOperationException(
                                "Set Admin:User in configuration or the ADMIN_USER environment variable.");

                        var password = configuration["Admin:Password"]
                            ?? Environment.GetEnvironmentVariable("ADMIN_PASSWORD")
                            ?? throw new InvalidOperationException(
                                "Set Admin:Password in configuration or the ADMIN_PASSWORD environment variable.");

                        await store.SaveAsync(
                            new AdminUser(
                                userName,
                                passwordHasher.Hash(password),
                                SecurityStamp: Guid.NewGuid().ToString("N")),
                            cancellationToken);
                    }
                }
                """;

            var plan = new GenerationPlan(
                name,
                [new GeneratedFile(Path.Combine(target.Directory, $"{seederName}.cs"), content)]);

            var result = new GenerationWriter(output, error, outputDirectory, interaction).Write(
                plan,
                new GenerationOptions(
                    parseResult.GetValue(arguments.Force),
                    parseResult.GetValue(arguments.DryRun)));

            if (result == 0)
            {
                CliStyle.WriteSuccess(output, "Admin user seeder generated.");
                CliStyle.WriteNextStep(output, "Run the app with `--seed-admin` or call the seeder from startup.");
            }

            return result;
        }
        catch (CliException exception)
        {
            error.WriteLine($"error: {exception.Message}");
            return 1;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error.WriteLine($"error: {exception.Message}");
            return 1;
        }
    }

}
