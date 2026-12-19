using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes <c>make:resource</c> from parsed command-line input.
/// </summary>
internal static class ApiResourceRunner
{
    public static int Run(
        ParseResult parseResult,
        ApiResourceArguments arguments,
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

            var requestedFields = parseResult.GetValue(arguments.Fields);
            var fields = CrudFieldParser.Parse(requestedFields, allowId: true);

            if (string.IsNullOrWhiteSpace(requestedFields))
            {
                var introspected = EntityIntrospector.TryReadResponseFields(
                    outputDirectory,
                    name,
                    CrudSettings.Load(outputDirectory));

                if (introspected is not null)
                {
                    fields = introspected;
                    output.WriteLine(
                        $"info: detected existing entity '{name}'; " +
                        "generating API resource from its source.");
                }
            }

            var context = new GenerationContext(
                name,
                baseNamespace,
                outputDirectory,
                parseResult.GetValue(arguments.Flat),
                TemplateCatalog.Discover(outputDirectory),
                new GenerationSettings(Fields: fields));

            var plan = GeneratorRegistry.Create(GeneratorKind.ApiResource, context);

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

}
