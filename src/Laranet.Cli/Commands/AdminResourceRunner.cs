using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>make:admin-resource</c> from parsed command-line input.
/// </summary>
internal static class AdminResourceRunner
{
    /// <summary>
    /// Identity-owned columns that must never become editable admin resource fields.
    /// </summary>
    private static readonly string[] IdentityManagedFields =
    [
        "Id",
        "PasswordHash",
        "SecurityStamp",
        "ConcurrencyStamp",
        "AccessFailedCount",
        "LockoutEnd",
        "LockoutEnabled",
        "TwoFactorEnabled",
        "PhoneNumber",
        "PhoneNumberConfirmed",
        "EmailConfirmed",
        "NormalizedEmail",
        "NormalizedUserName",
    ];

    public static int Run(
        ParseResult parseResult,
        AdminResourceArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        return CliGuard.Run(
            () => Execute(parseResult, arguments, input, output, error),
            error);
    }

    private static int Execute(
        ParseResult parseResult,
        AdminResourceArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        var interaction = parseResult.GetValue(arguments.Interactive)
                ? new ConsoleInteraction(input, output)
                : null;

        var name = InputResolver.ResolveName(parseResult, arguments.Name, interaction);
        var outputDirectory = Path.GetFullPath(
            parseResult.GetValue(arguments.Output) ?? ".");

        var baseNamespace = InputResolver.ResolveNamespace(
            parseResult,
            arguments.Namespace,
            interaction,
            outputDirectory);

        var fields = CrudFieldParser.Parse(parseResult.GetValue(arguments.Fields), allowId: true);
        var policy = parseResult.GetValue(arguments.Policy);

        // Auto-detect fields without requiring a source-declared key: Identity
        // entities inherit their Id from ASP.NET Core Identity.
        var settings = CrudSettings.Load(outputDirectory);
        var detected = EntityIntrospector.TryReadResponseFields(outputDirectory, name, settings);

        if (detected is not null && string.IsNullOrWhiteSpace(parseResult.GetValue(arguments.Fields)))
        {
            fields = detected
                .Where(field => !settings.IsServerManaged(field.Name) &&
                    !IdentityManagedFields.Contains(field.Name, StringComparer.OrdinalIgnoreCase))
                .ToArray();
            output.WriteLine(
                $"info: detected existing entity '{name}'; generating Admin resource from its source.");
        }

        var context = new GenerationContext(
            name,
            baseNamespace,
            outputDirectory,
            parseResult.GetValue(arguments.Flat),
            TemplateCatalog.Discover(outputDirectory),
            new GenerationSettings(Fields: fields));

        var plan = new AdminResourceGenerator(policy).Create(context);

        return new GenerationWriter(output, error, outputDirectory, interaction).Write(
            plan,
            new GenerationOptions(
                parseResult.GetValue(arguments.Force),
                parseResult.GetValue(arguments.DryRun)));
    }
}
