namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a standalone Razor view.
/// </summary>
internal sealed class ViewGenerator : IGenerator
{
    private static readonly string Template = TemplateResources.Generator("view");

    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var segments = context.Name
            .Split('/', StringSplitOptions.RemoveEmptyEntries);
        var viewName = segments[^1];
        var directory = context.Flat
            ? context.OutputDirectory
            : Path.Combine([context.OutputDirectory, "Views", .. segments[..^1]]);

        return new GenerationPlan(context.Name, [
            new GeneratedFile(
                Path.Combine(directory, $"{viewName}.cshtml"),
                GeneratorSupport.Render(
                    GeneratorKind.View,
                    context,
                    context.BaseNamespace,
                    viewName,
                    (_, _) => TemplateRenderer.Render(
                        Template,
                        new Dictionary<string, string>
                        {
                            ["ViewName"] = viewName,
                            ["ProjectName"] = context.BaseNamespace,
                        }))),
        ]);
    }
}
