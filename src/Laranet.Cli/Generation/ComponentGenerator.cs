namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a reusable Razor partial under <c>Views/Shared/Components/</c>.
/// </summary>
internal sealed class ComponentGenerator : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var raw = context.Name.Trim();

        if (raw.EndsWith(".cshtml", StringComparison.OrdinalIgnoreCase))
        {
            raw = raw[..^".cshtml".Length];
        }

        var name = NameNormalizer.Normalize(raw.TrimStart('_'));
        var directory = context.Flat
            ? context.OutputDirectory
            : Path.Combine(context.OutputDirectory, "Views", "Shared", "Components");
        var content = GeneratorSupport.Render(
            GeneratorKind.Component,
            context,
            context.BaseNamespace,
            name,
            (_, typeName) => TemplateRenderer.Render(
                TemplateResources.Generator("component"),
                new Dictionary<string, string>
                {
                    ["Name"] = typeName,
                }));

        return new GenerationPlan(context.Name, [
            new GeneratedFile(Path.Combine(directory, $"_{name}.cshtml"), content),
        ]);
    }
}
