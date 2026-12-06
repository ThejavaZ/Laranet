namespace Laranet.Cli.Generation;

internal static class AdminResourceTemplates
{
    public static string Render(
        string @namespace,
        string resourceName,
        string entityName,
        IReadOnlyList<CrudField> fields,
        string policyName,
        string? entityNamespace = null)
    {
        var entityUsing =
            string.IsNullOrWhiteSpace(entityNamespace) ||
            string.Equals(entityNamespace, @namespace, StringComparison.Ordinal)
                ? string.Empty
                : $"using {entityNamespace};\n";

        var fieldLines = fields.Count == 0
            ? "        // Add fields here."
            : string.Join(
                "\n",
                fields.Select(field =>
                {
                    var chain = $"        resource.Field(model => model.{field.Name})";

                    if (field.IsString)
                    {
                        chain += ".Searchable()";
                    }

                    if (field.IsRequired)
                    {
                        chain += ".Required()";
                    }

                    if (field.MaxLength is > 0)
                    {
                        chain += $".MaxLength({field.MaxLength})";
                    }

                    return chain + ";";
                }));

        return $$"""
            using Laranet.Admin;
            {{entityUsing}}
            namespace {{@namespace}};

            public sealed class {{resourceName}} : AdminResource<{{entityName}}>
            {
                protected override void Configure(AdminResourceBuilder<{{entityName}}> resource)
                {
            {{fieldLines}}
                    resource.Permission("{{policyName}}");
                }
            }
            """;
    }
}
