namespace Laranet.Cli.Generation;

/// <summary>
/// Generates an HTTP list query object bound with <c>[FromQuery]</c>.
/// </summary>
/// <remarks>
/// This is not the CQRS query of <see cref="GeneratorKind.Query"/>: it produces the
/// paging and filter object a list endpoint receives from the query string. In a
/// <c>laranet</c> project it extends the generated <c>Common/PagedQuery</c>; elsewhere
/// it is self-contained so the file compiles on its own.
/// </remarks>
internal sealed class ListQueryGenerator : IGenerator
{
    private static readonly string Template = TemplateResources.Generator("listquery");

    private const string SelfContainedPaging = """
            /// <summary>The maximum page size an endpoint accepts.</summary>
            public const int MaxPageSize = 100;

            /// <summary>The requested page, starting at 1.</summary>
            [Range(1, int.MaxValue)]
            public int Page { get; set; } = 1;

            /// <summary>Items per page, clamped to <see cref="MaxPageSize"/>.</summary>
            [Range(1, MaxPageSize)]
            public int PageSize { get; set; } = 25;

            /// <summary>Free-text search term.</summary>
            public string? Search { get; set; }

            /// <summary>Property name to order by; validated against an allowlist.</summary>
            public string? SortBy { get; set; }

            /// <summary>Whether to sort descending.</summary>
            public bool SortDescending { get; set; }
        """;

    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var target = GeneratorSupport.ResolveTarget(context, "App", "Http", "Queries");
        var typeName = NameNormalizer.EnsureSuffix(context.Name, "Query");
        var entityName = typeName[..^"Query".Length];
        var inherits = LaranetProjectDetector.IsLaranetProject(context.OutputDirectory);
        var members = new List<string>();

        if (!inherits)
        {
            members.Add(
                "    // This project has no shared PagedQuery yet; these members mirror the\n" +
                "    // Laranet template's Common/PagedQuery. Replace them with your shared\n" +
                "    // type when the project has one.\n" +
                "\n" +
                SelfContainedPaging);
        }

        members.AddRange((context.Settings?.Fields ?? []).Select(Property));

        var content = GeneratorSupport.Render(
            GeneratorKind.ListQuery,
            context,
            target.Namespace,
            typeName,
            (ns, name) => TemplateRenderer.Render(
                Template,
                new Dictionary<string, string>
                {
                    ["Usings"] = inherits
                        ? $"using {context.BaseNamespace}.Common;\n"
                        : "using System.ComponentModel.DataAnnotations;\n",
                    ["Namespace"] = ns,
                    ["Entity"] = entityName,
                    ["Name"] = name,
                    ["Inheritance"] = inherits ? " : PagedQuery" : string.Empty,
                    ["Body"] = string.Join("\n\n", members),
                }));

        return new GenerationPlan(context.Name, [
            new GeneratedFile(Path.Combine(target.Directory, $"{typeName}.cs"), content),
        ]);
    }

    private static string Property(CrudField field)
    {
        // Filters are optional by nature, so every declared field is nullable.
        return "    /// <summary>Optional " + field.Name + " filter.</summary>\n" +
            $"    public {field.Type}? {field.Name} {{ get; set; }}";
    }
}
