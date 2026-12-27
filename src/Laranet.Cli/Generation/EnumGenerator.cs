using Laranet.Cli.Generation;

namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a plain C# enum with optional values, underlying type, and flags.
/// </summary>
internal sealed class EnumGenerator : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var settings = context.Settings ?? new GenerationSettings();
        var target = GeneratorSupport.ResolveTarget(context, "Enums");
        var typeName = NameNormalizer.Normalize(context.Name);
        var values = settings.EnumValues ?? [];
        var underlyingType = settings.EnumUnderlyingType ?? "int";
        var isFlags = settings.EnumFlags;
        var members = values.Count == 0
            ? "    // Add enum members."
            : string.Join(",\n", values.Select(value => $"    {value}"));

        var content = GeneratorSupport.Render(
            GeneratorKind.Enum,
            context,
            target.Namespace,
            typeName,
            (ns, name) => TemplateRenderer.Render(
                TemplateResources.Generator("enum"),
                new Dictionary<string, string>
                {
                    ["FlagsUsing"] = isFlags ? "using System;\n\n" : string.Empty,
                    ["Namespace"] = ns,
                    ["FlagsAttribute"] = isFlags ? "[Flags]\n" : string.Empty,
                    ["Name"] = name,
                    ["UnderlyingType"] = underlyingType,
                    ["Values"] = members,
                }));

        return new GenerationPlan(context.Name, [
            new GeneratedFile(Path.Combine(target.Directory, $"{typeName}.cs"), content),
        ]);
    }
}
