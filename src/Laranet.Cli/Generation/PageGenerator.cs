namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a standalone Razor page with a route derived from its path.
/// </summary>
internal sealed class PageGenerator : IGenerator
{
    private static readonly string Template = TemplateResources.Generator("page");

    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var segments = context.Name
            .Split('/', StringSplitOptions.RemoveEmptyEntries);
        var pageName = segments[^1];
        var route = "/" + string.Join('/', segments);
        var directory = context.Flat
            ? context.OutputDirectory
            : Path.Combine([context.OutputDirectory, "Pages", .. segments[..^1]]);

        return new GenerationPlan(context.Name, [
            new GeneratedFile(
                Path.Combine(directory, $"{pageName}.cshtml"),
                GeneratorSupport.Render(
                    GeneratorKind.Page,
                    context,
                    context.BaseNamespace,
                    pageName,
                    (_, _) => TemplateRenderer.Render(
                        Template,
                        new Dictionary<string, string>
                        {
                            ["PageName"] = pageName,
                            ["ProjectName"] = context.BaseNamespace,
                            ["Route"] = route,
                        }))),
        ]);
    }
}
