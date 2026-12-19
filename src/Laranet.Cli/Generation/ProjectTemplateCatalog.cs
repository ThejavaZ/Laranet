namespace Laranet.Cli.Generation;

/// <summary>
/// One file produced by a project template, with a factory for its content.
/// </summary>
/// <param name="Path">The path relative to the project or layer directory.</param>
/// <param name="Content">Builds the file content from the generation values.</param>
internal sealed record ProjectFileDefinition(
    string Path,
    Func<ProjectGenerationValues, string> Content);

/// <summary>
/// The values available to a project file factory.
/// </summary>
/// <param name="ProjectName">The project folder name.</param>
/// <param name="RootNamespace">The root namespace of the application.</param>
/// <param name="Layer">The layer, for multi-project templates.</param>
internal sealed record ProjectGenerationValues(
    string ProjectName,
    string RootNamespace,
    ProjectLayer? Layer = null);

/// <summary>
/// One project in a multi-project template, declared once and built per application.
/// </summary>
/// <param name="FolderSuffix">The suffix appended to the project folder name.</param>
/// <param name="NamespaceSuffix">The suffix appended to the root namespace.</param>
/// <param name="Sdk">The MSBuild SDK.</param>
/// <param name="Role">The responsibility of the project.</param>
/// <param name="References">The folder suffixes of the referenced layers.</param>
/// <param name="Files">The files owned by the layer.</param>
internal sealed record ProjectLayerDefinition(
    string FolderSuffix,
    string NamespaceSuffix,
    string Sdk,
    ProjectLayerRole Role,
    IReadOnlyList<string> References,
    IReadOnlyList<ProjectFileDefinition> Files)
{
    /// <summary>
    /// Builds the concrete layer for an application name and namespace.
    /// </summary>
    /// <param name="projectName">The project folder name.</param>
    /// <param name="rootNamespace">The root namespace.</param>
    /// <returns>The resolved layer.</returns>
    public ProjectLayer Build(string projectName, string rootNamespace)
    {
        return new ProjectLayer(
            $"{projectName}.{FolderSuffix}",
            $"{rootNamespace}.{NamespaceSuffix}",
            Sdk,
            Role,
            [.. References.Select(reference => $"{projectName}.{reference}")]);
    }
}

/// <summary>
/// Everything that defines a project template. Adding a template means adding one
/// entry here instead of extending a switch cascade.
/// </summary>
/// <param name="Kind">The template identifier.</param>
/// <param name="Name">The canonical CLI name.</param>
/// <param name="Aliases">Alternative CLI names.</param>
/// <param name="Sdk">The SDK of a single-project template.</param>
/// <param name="IsExecutable">Whether the single project is an executable.</param>
/// <param name="Files">The files of a single-project template.</param>
/// <param name="Layers">The projects of a multi-project template.</param>
internal sealed record ProjectTemplateDefinition(
    ProjectTemplate Kind,
    string Name,
    IReadOnlyList<string> Aliases,
    string Sdk,
    bool IsExecutable,
    IReadOnlyList<ProjectFileDefinition> Files,
    IReadOnlyList<ProjectLayerDefinition> Layers)
{
    /// <summary>
    /// Gets a value indicating whether the template generates more than one project.
    /// </summary>
    public bool IsMultiProject => Layers.Count > 0;

    /// <summary>
    /// Gets the folder suffix of the runnable host, when there is one.
    /// </summary>
    public string? HostFolderSuffix => Layers
        .FirstOrDefault(layer => layer.Role == ProjectLayerRole.Host)
        ?.FolderSuffix;
}

/// <summary>
/// The project templates available to <c>laranet new</c>.
/// </summary>
internal static class ProjectTemplateCatalog
{
    private static readonly IReadOnlyDictionary<ProjectTemplate, ProjectTemplateDefinition> Definitions =
        new Dictionary<ProjectTemplate, ProjectTemplateDefinition>
        {
            [ProjectTemplate.MinimalApi] = new(
                ProjectTemplate.MinimalApi,
                "minimal-api",
                ["minimal", "webapi", "web-api"],
                ProjectTemplates.WebSdk,
                IsExecutable: false,
                [
                    new ProjectFileDefinition(
                        "Program.cs",
                        _ => ProjectTemplates.MinimalApiProgram),
                ],
                []),
            [ProjectTemplate.Mvc] = new(
                ProjectTemplate.Mvc,
                "mvc",
                [],
                ProjectTemplates.WebSdk,
                IsExecutable: false,
                [
                    new ProjectFileDefinition(
                        "Program.cs",
                        _ => ProjectTemplates.MvcProgram),
                    new ProjectFileDefinition(
                        "Controllers/HomeController.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.MvcHomeController,
                            ("{{Namespace}}", $"{values.RootNamespace}.Controllers"))),
                    new ProjectFileDefinition(
                        "Views/Home/Index.cshtml",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.MvcIndexView,
                            ("{{ProjectName}}", values.ProjectName))),
                    new ProjectFileDefinition(
                        "Views/Shared/_Layout.cshtml",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.MvcLayoutView,
                            ("{{ProjectName}}", values.ProjectName))),
                    new ProjectFileDefinition(
                        "Views/_ViewImports.cshtml",
                        _ => ProjectTemplates.MvcViewImports),
                    new ProjectFileDefinition(
                        "Views/_ViewStart.cshtml",
                        _ => ProjectTemplates.MvcViewStart),
                ],
                []),
            [ProjectTemplate.Layered] = new(
                ProjectTemplate.Layered,
                "layered",
                [],
                ProjectTemplates.WebSdk,
                IsExecutable: false,
                [],
                BuildLayers(hexagonal: false)),
            [ProjectTemplate.Hexagonal] = new(
                ProjectTemplate.Hexagonal,
                "hexagonal",
                [],
                ProjectTemplates.WebSdk,
                IsExecutable: false,
                [],
                BuildLayers(hexagonal: true)),
            [ProjectTemplate.Modular] = new(
                ProjectTemplate.Modular,
                "modular",
                [],
                ProjectTemplates.WebSdk,
                IsExecutable: false,
                [
                    new ProjectFileDefinition(
                        "Program.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ModularProgram,
                            ("{{FeaturesNamespace}}", $"{values.RootNamespace}.Features.Catalog"))),
                    new ProjectFileDefinition(
                        "Features/Catalog/Product.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ModularProduct,
                            ("{{Namespace}}", $"{values.RootNamespace}.Features.Catalog"))),
                    new ProjectFileDefinition(
                        "Features/Catalog/CatalogService.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ModularCatalogService,
                            ("{{Namespace}}", $"{values.RootNamespace}.Features.Catalog"))),
                    new ProjectFileDefinition(
                        "Features/Catalog/CatalogEndpoints.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ModularCatalogEndpoints,
                            ("{{Namespace}}", $"{values.RootNamespace}.Features.Catalog"))),
                ],
                []),
            [ProjectTemplate.Console] = new(
                ProjectTemplate.Console,
                "console",
                [],
                ProjectTemplates.LibrarySdk,
                IsExecutable: true,
                [
                    new ProjectFileDefinition(
                        "Program.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ConsoleProgram,
                            ("{{Namespace}}", values.RootNamespace))),
                ],
                []),
        };

    /// <summary>
    /// Gets the canonical names accepted on the command line.
    /// </summary>
    public static IReadOnlyList<string> Names { get; } =
        [.. Definitions.Values.Select(definition => definition.Name)];

    /// <summary>
    /// Resolves the definition of a template.
    /// </summary>
    /// <param name="template">The template identifier.</param>
    /// <returns>The definition.</returns>
    public static ProjectTemplateDefinition Resolve(ProjectTemplate template)
    {
        return Definitions.TryGetValue(template, out var definition)
            ? definition
            : throw new ArgumentOutOfRangeException(nameof(template), template, null);
    }

    /// <summary>
    /// Parses a template name supplied on the command line.
    /// </summary>
    /// <param name="value">The name or alias, or <see langword="null"/> for the default.</param>
    /// <returns>The parsed template.</returns>
    public static ProjectTemplate Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return ProjectTemplate.MinimalApi;
        }

        var requested = value.Trim().ToLowerInvariant();

        foreach (var definition in Definitions.Values)
        {
            if (string.Equals(definition.Name, requested, StringComparison.Ordinal) ||
                definition.Aliases.Contains(requested, StringComparer.Ordinal))
            {
                return definition.Kind;
            }
        }

        throw new CliException(
            $"'{value}' is not a known template. Use {string.Join(", ", Names)}.");
    }

    private static IReadOnlyList<ProjectLayerDefinition> BuildLayers(bool hexagonal)
    {
        var storeFolder = hexagonal ? "Ports" : "Abstractions";
        var adapterFolder = hexagonal ? "Adapters" : "Persistence";

        return
        [
            new ProjectLayerDefinition(
                "Domain",
                "Domain",
                ProjectTemplates.LibrarySdk,
                ProjectLayerRole.Domain,
                [],
                [
                    new ProjectFileDefinition(
                        "Entities/Product.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ProductEntity,
                            ("{{Namespace}}", $"{values.Layer!.RootNamespace}.Entities"))),
                ]),
            new ProjectLayerDefinition(
                "Application",
                "Application",
                ProjectTemplates.LibrarySdk,
                ProjectLayerRole.Application,
                ["Domain"],
                [
                    new ProjectFileDefinition(
                        $"{storeFolder}/IProductStore.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ProductStoreInterface,
                            ("{{Namespace}}", $"{values.Layer!.RootNamespace}.{storeFolder}"),
                            ("{{DomainNamespace}}", $"{values.RootNamespace}.Domain.Entities"))),
                    new ProjectFileDefinition(
                        "Products/ProductCatalog.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.ProductCatalog,
                            ("{{Namespace}}", $"{values.Layer!.RootNamespace}.Products"),
                            ("{{StoreNamespace}}", $"{values.Layer!.RootNamespace}.{storeFolder}"),
                            ("{{DomainNamespace}}", $"{values.RootNamespace}.Domain.Entities"))),
                ]),
            new ProjectLayerDefinition(
                "Infrastructure",
                "Infrastructure",
                ProjectTemplates.LibrarySdk,
                ProjectLayerRole.Infrastructure,
                ["Application", "Domain"],
                [
                    new ProjectFileDefinition(
                        $"{adapterFolder}/InMemoryProductStore.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.InMemoryProductStore,
                            ("{{Namespace}}", $"{values.Layer!.RootNamespace}.{adapterFolder}"),
                            ("{{StoreNamespace}}", $"{values.RootNamespace}.Application.{storeFolder}"),
                            ("{{DomainNamespace}}", $"{values.RootNamespace}.Domain.Entities"))),
                ]),
            new ProjectLayerDefinition(
                "Web",
                "Web",
                ProjectTemplates.WebSdk,
                ProjectLayerRole.Host,
                ["Application", "Infrastructure"],
                [
                    new ProjectFileDefinition(
                        "Program.cs",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.HostProgram,
                            ("{{StoreNamespace}}", $"{values.RootNamespace}.Application.{storeFolder}"),
                            ("{{CatalogNamespace}}", $"{values.RootNamespace}.Application.Products"),
                            ("{{AdapterNamespace}}", $"{values.RootNamespace}.Infrastructure.{adapterFolder}"))),
                ]),
        ];
    }
}
