namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a request DTO and its FluentValidation validator.
/// </summary>
internal sealed class RequestGenerator : IGenerator
{
    private static readonly string RequestTemplate = TemplateResources.Generator("request");
    private static readonly string ValidatorTemplate = TemplateResources.Generator("requestvalidator");

    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var requestTypeName = NameNormalizer.EnsureSuffix(context.Name, "Request");
        var name = requestTypeName.EndsWith("Request", StringComparison.Ordinal)
            ? requestTypeName[..^"Request".Length]
            : requestTypeName;
        var fields = context.Settings?.Fields ?? [new CrudField("Name", "string", IsNullable: false)];
        var requests = GeneratorSupport.ResolveTarget(context, "App", "Http", "Requests");
        var validators = GeneratorSupport.ResolveTarget(context, "App", "Http", "Validations");
        var properties = string.Join('\n', fields.Select(Property));
        var rules = string.Join('\n', fields.Select(Rule));

        if (rules.Length == 0)
        {
            rules = "        // Add rules for the fields that need validation.";
        }

        return new GenerationPlan(context.Name, [
            new GeneratedFile(
                Path.Combine(requests.Directory, $"{requestTypeName}.cs"),
                GeneratorSupport.Render(
                    GeneratorKind.Request,
                    context,
                    requests.Namespace,
                    requestTypeName,
                    (ns, _) => TemplateRenderer.Render(
                        RequestTemplate,
                        new Dictionary<string, string>
                        {
                            ["Namespace"] = ns,
                            ["Name"] = name,
                            ["Properties"] = properties,
                        }))),
            new GeneratedFile(
                Path.Combine(validators.Directory, $"{name}RequestValidator.cs"),
                GeneratorSupport.Render(
                    GeneratorKind.RequestValidator,
                    context,
                    validators.Namespace,
                    requestTypeName,
                    (ns, _) => TemplateRenderer.Render(
                        ValidatorTemplate,
                        new Dictionary<string, string>
                        {
                            ["Namespace"] = ns,
                            ["RequestNamespace"] = requests.Namespace,
                            ["Name"] = name,
                            ["Rules"] = rules,
                        }))),
        ]);
    }

    private static string Property(CrudField field)
    {
        if (field.Type != "string")
        {
            return $"    public {field.Declaration} {field.Name} {{ get; init; }}";
        }

        var attributes = field.IsRequired
            ? "    [Required]\n    [StringLength(100)]\n"
            : "    [StringLength(100)]\n";
        var initializer = field.RequiresDefault ? " = string.Empty;" : ";";

        return $"{attributes}    public {field.Declaration} {field.Name} {{ get; init; }}{initializer}";
    }

    private static string Rule(CrudField field)
    {
        if (field.Type != "string")
        {
            return string.Empty;
        }

        var rule = $"RuleFor(request => request.{field.Name})";

        if (field.IsRequired)
        {
            rule += ".NotEmpty()";
        }

        if (field.Name.Contains("Email", StringComparison.OrdinalIgnoreCase))
        {
            rule += ".EmailAddress()";
        }

        return "        " + rule + ".MaximumLength(100);";
    }
}
