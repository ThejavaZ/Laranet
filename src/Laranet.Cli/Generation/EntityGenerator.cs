namespace Laranet.Cli.Generation;

/// <summary>
/// Generates a persisted object with its EF Core configuration and, when applicable,
/// its DbSet.
/// </summary>
internal sealed class EntityGenerator : IGenerator
{
    private static readonly string EntityTemplate = TemplateResources.Generator("entity");
    private static readonly string ConfigurationTemplate = TemplateResources.Generator("entityconfiguration");
    private static readonly string DbSetTemplate = TemplateResources.Generator("entitydbset");

    private static readonly HashSet<string> BaseProperties = new(StringComparer.Ordinal)
    {
        "Id", "UUID", "Name", "Description", "Status",
        "CreatedAt", "UpdatedAt", "IsDeleted", "DeletedAt",
    };

    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        var name = context.Name;
        var isLaranet = LaranetProjectDetector.IsLaranetProject(context.OutputDirectory);
        var fields = (context.Settings?.Fields ?? [])
            .Where(field => !isLaranet || !BaseProperties.Contains(field.Name))
            .ToArray();
        var models = GeneratorSupport.ResolveTarget(context, "Models");
        var configurations = GeneratorSupport.ResolveTarget(context, "Configurations");
        var table = CrudNames.PluralizeType(name);
        var properties = isLaranet && fields.Length == 0
            ? string.Empty
            : string.Join('\n', fields.Select(Property));
        var configurationLines = fields
            .Where(field => field.Type == "string")
            .Select(field => $"        builder.Property(entity => entity.{field.Name}).HasMaxLength(255);")
            .ToArray();
        var configuration = configurationLines.Length == 0
            ? string.Empty
            : string.Join('\n', configurationLines) + "\n";

        var files = new List<GeneratedFile>
        {
            new(
                Path.Combine(models.Directory, $"{name}.cs"),
                GeneratorSupport.Render(
                    GeneratorKind.Entity,
                    context,
                    models.Namespace,
                    name,
                    (_, _) => TemplateRenderer.Render(
                        EntityTemplate,
                        new Dictionary<string, string>
                        {
                            ["Namespace"] = models.Namespace,
                            ["Name"] = name,
                            ["CommonUsing"] = isLaranet
                                ? $"using {context.BaseNamespace}.Common;\n"
                                : string.Empty,
                            ["BaseClass"] = isLaranet ? " : Entity" : string.Empty,
                            ["BaseProperties"] = isLaranet ? string.Empty : BaseMemberBlock(),
                            ["Properties"] = properties,
                        }))),
            new(
                Path.Combine(configurations.Directory, $"{name}Configuration.cs"),
                GeneratorSupport.Render(
                    GeneratorKind.EntityConfiguration,
                    context,
                    configurations.Namespace,
                    name,
                    (_, _) => TemplateRenderer.Render(
                        ConfigurationTemplate,
                        new Dictionary<string, string>
                        {
                            ["Namespace"] = configurations.Namespace,
                            ["EntityNamespace"] = models.Namespace,
                            ["Name"] = name,
                            ["Table"] = table,
                            ["Configuration"] = configuration,
                        }))),
        };

        if (isLaranet)
        {
            var dbSets = Path.Combine(context.OutputDirectory, "Database", "DbSets");

            files.Add(new GeneratedFile(
                Path.Combine(dbSets, $"{name}DbSet.cs"),
                GeneratorSupport.Render(
                    GeneratorKind.EntityDbSet,
                    context,
                    $"{context.BaseNamespace}.DbContexts",
                    name,
                    (_, _) => TemplateRenderer.Render(
                        DbSetTemplate,
                        new Dictionary<string, string>
                        {
                            ["Namespace"] = $"{context.BaseNamespace}.DbContexts",
                            ["EntityNamespace"] = models.Namespace,
                            ["Name"] = name,
                            ["Plural"] = table,
                        }))));
        }

        return new GenerationPlan(name, files);
    }

    private static string Property(CrudField field)
    {
        var initializer = field.RequiresDefault ? " = string.Empty;" : string.Empty;

        return $"    public {field.Declaration} {field.Name} {{ get; set; }}{initializer}";
    }

    private static string BaseMemberBlock() =>
        "    [Key]\n" +
        "    public int Id { get; set; }\n\n" +
        "    public Guid UUID { get; set; } = Guid.NewGuid();\n\n" +
        "    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;\n" +
        "    public DateTimeOffset? UpdatedAt { get; set; }\n\n" +
        "    public bool IsDeleted { get; set; }\n" +
        "    public DateTimeOffset? DeletedAt { get; set; }\n\n";
}
