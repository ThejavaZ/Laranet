using System.CommandLine;
using Laranet.Cli.Generation;

namespace Laranet.Cli.Commands;

/// <summary>
/// Executes generator commands from parsed command-line input.
/// </summary>
internal static class GeneratorRunner
{
    public static int Run(
        GeneratorKind kind,
        ParseResult parseResult,
        GeneratorArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error,
        Func<ParseResult, GenerationSettings?>? settingsFactory = null)
    {
        return CliGuard.Run(
            () => Execute(kind, parseResult, arguments, input, output, error, settingsFactory),
            error);
    }

    private static int Execute(
        GeneratorKind kind,
        ParseResult parseResult,
        GeneratorArguments arguments,
        TextReader input,
        TextWriter output,
        TextWriter error,
        Func<ParseResult, GenerationSettings?>? settingsFactory)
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

        var context = new GenerationContext(
            name,
            baseNamespace,
            outputDirectory,
            parseResult.GetValue(arguments.Flat),
            TemplateCatalog.Discover(outputDirectory),
            settingsFactory?.Invoke(parseResult));

        var plan = GeneratorRegistry.Create(kind, context);

        return new GenerationWriter(output, error, outputDirectory, interaction).Write(
            plan,
            new GenerationOptions(
                parseResult.GetValue(arguments.Force),
                parseResult.GetValue(arguments.DryRun)));
    }
}

/// <summary>
/// Holds the command-line symbols used by a generator command.
/// </summary>
internal record GeneratorArguments(
    Argument<string?> Name,
    Option<string> Output,
    Option<string?> Namespace,
    Option<bool> Force,
    Option<bool> DryRun,
    Option<bool> Flat,
    Option<bool> Interactive);
