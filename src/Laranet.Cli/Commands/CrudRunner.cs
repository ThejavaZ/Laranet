using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>make:crud</c> from parsed command-line input.
/// </summary>
internal static class CrudRunner
{
    public static int Run(
        ParseResult parseResult,
        CrudArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        try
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

            var profile = ResolveProfile(parseResult, arguments, interaction);
            var fromModel = parseResult.GetValue(arguments.FromModel);
            var scaffold = parseResult.GetValue(arguments.Scaffold);

            if (fromModel && scaffold)
            {
                throw new CliException("Use either --from-model or --scaffold, not both.");
            }

            var detectedMetadata = EntityIntrospector.TryRead(
                outputDirectory,
                name,
                CrudSettings.Load(outputDirectory));

            if (fromModel && detectedMetadata is null)
            {
                throw new CliException(
                    $"Could not find an existing entity named '{name}'. " +
                    "Use --scaffold to generate a new entity.");
            }

            var metadata = scaffold ? null : detectedMetadata;

            if (metadata is not null)
            {
                output.WriteLine(
                    $"info: detected existing entity '{name}'; generating CRUD from its source.");
            }

            var fields = metadata is null
                ? CrudFieldParser.Parse(parseResult.GetValue(arguments.Fields))
                : metadata.RequestFields;
            var dbContextType = InputResolver.ResolveContext(
                parseResult,
                arguments.Context,
                interaction,
                outputDirectory);

            var context = new GenerationContext(
                name,
                baseNamespace,
                outputDirectory,
                parseResult.GetValue(arguments.Flat),
                TemplateCatalog.Discover(outputDirectory));

            var plan = new CrudGenerator(profile, fields, dbContextType, metadata).Create(context);

            return new GenerationWriter(output, error, outputDirectory, interaction).Write(
                plan,
                new GenerationOptions(
                    parseResult.GetValue(arguments.Force),
                    parseResult.GetValue(arguments.DryRun)));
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

    private static CrudProfile ResolveProfile(
        ParseResult parseResult,
        CrudArguments arguments,
        ConsoleInteraction? interaction)
    {
        var value = parseResult.GetValue(arguments.Profile);

        return interaction is not null && string.IsNullOrWhiteSpace(value)
            ? interaction.AskCrudProfile()
            : CrudProfileParser.Parse(value);
    }

}
