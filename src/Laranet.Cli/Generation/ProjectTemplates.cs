namespace Laranet.Cli.Generation;

/// <summary>
/// Contains the file contents used to create new projects.
/// </summary>
internal static class ProjectTemplates
{
    internal const string WebSdk = "Microsoft.NET.Sdk.Web";
    internal const string LibrarySdk = "Microsoft.NET.Sdk";

    internal const string MinimalApiProgram = """
        var builder = WebApplication.CreateBuilder(args);

        var app = builder.Build();

        app.MapGet("/", () => Results.Ok(new { Status = "running" }));
        app.MapGet("/health", () => Results.Ok(new { Status = "healthy" }));

        app.Run();

        """;

    internal const string ConsoleProgram = """
        Console.WriteLine("{{Namespace}} is ready.");

        """;

    internal const string MvcProgram = """
        using {{Namespace}}.Routes;

        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllersWithViews();
        builder.Services.AddRazorPages();

        var app = builder.Build();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }

        app.UseHttpsRedirection();
        app.UseRouting();
        app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");

        app.UseAuthorization();

        app.MapGet("/health", () => Results.Ok(new { Status = "healthy" }));
        app.MapApiRoutes();
        app.MapWebRoutes();

        app.Run();

        """;

    internal const string MvcHomeController = """
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;

        namespace {{Namespace}};

        public sealed class HomeController : Controller
        {
            public IActionResult Welcome()
            {
                return View();
            }

            public IActionResult Error(int? id)
            {
                ViewData["StatusCode"] = id ?? StatusCodes.Status500InternalServerError;

                return View();
            }
        }

        """;

    internal const string MvcLayoutView = """
        <!DOCTYPE html>
        <html lang="en">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <title>@ViewData["Title"] - {{ProjectName}}</title>
        </head>
        <body>
            <main>
                @RenderBody()
            </main>
        </body>
        </html>

        """;

    internal const string MvcIndexView = """
        @{
            ViewData["Title"] = "Home";
        }

        <h1>Welcome to {{ProjectName}}</h1>
        <p>Your MVC application is running.</p>

        """;

    internal const string MvcViewImports = """
        @addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers

        """;

    internal const string MvcViewStart = """
        @{
            Layout = "_Layout";
        }

        """;

    internal const string ModularProgram = """
        using {{FeaturesNamespace}};

        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSingleton<CatalogService>();

        var app = builder.Build();

        app.MapGet("/", () => Results.Ok(new { Status = "running" }));
        app.MapGet("/health", () => Results.Ok(new { Status = "healthy" }));
        app.MapCatalogEndpoints();

        app.Run();

        """;

    internal const string ModularProduct = """
        namespace {{Namespace}};

        public sealed record Product(Guid Id, string Name);

        """;

    internal const string ModularCatalogService = """
        namespace {{Namespace}};

        public sealed class CatalogService
        {
            private readonly List<Product> _products = [];

            public IReadOnlyList<Product> All() => _products;

            public Product Add(string name)
            {
                var product = new Product(Guid.NewGuid(), name);
                _products.Add(product);
                return product;
            }
        }

        """;

    internal const string ModularCatalogEndpoints = """
        namespace {{Namespace}};

        public static class CatalogEndpoints
        {
            public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder endpoints)
            {
                var group = endpoints.MapGroup("/catalog");

                group.MapGet("/", (CatalogService service) => Results.Ok(service.All()));
                group.MapPost("/", (CreateProduct request, CatalogService service) =>
                {
                    var product = service.Add(request.Name);
                    return Results.Created($"/catalog/{product.Id}", product);
                });

                return endpoints;
            }
        }

        public sealed record CreateProduct(string Name);

        """;

    internal const string ProductEntity = """
        namespace {{Namespace}};

        public sealed record Product(Guid Id, string Name);

        """;

    internal const string ProductStoreInterface = """
        using {{DomainNamespace}};

        namespace {{Namespace}};

        public interface IProductStore
        {
            IReadOnlyList<Product> All();

            void Add(Product product);
        }

        """;

    internal const string ProductCatalog = """
        using {{StoreNamespace}};
        using {{DomainNamespace}};

        namespace {{Namespace}};

        public sealed class ProductCatalog(IProductStore store)
        {
            public IReadOnlyList<Product> All() => store.All();

            public Product Add(string name)
            {
                var product = new Product(Guid.NewGuid(), name);
                store.Add(product);
                return product;
            }
        }

        """;

    internal const string InMemoryProductStore = """
        using {{StoreNamespace}};
        using {{DomainNamespace}};

        namespace {{Namespace}};

        public sealed class InMemoryProductStore : IProductStore
        {
            private readonly List<Product> _products = [];

            public IReadOnlyList<Product> All() => _products;

            public void Add(Product product) => _products.Add(product);
        }

        """;

    internal const string HostProgram = """
        using {{StoreNamespace}};
        using {{CatalogNamespace}};
        using {{AdapterNamespace}};

        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSingleton<IProductStore, InMemoryProductStore>();
        builder.Services.AddSingleton<ProductCatalog>();

        var app = builder.Build();

        app.MapGet("/", () => Results.Ok(new { Status = "running" }));
        app.MapGet("/health", () => Results.Ok(new { Status = "healthy" }));
        app.MapGet("/products", (ProductCatalog catalog) => Results.Ok(catalog.All()));
        app.MapPost("/products", (CreateProduct request, ProductCatalog catalog) =>
        {
            var product = catalog.Add(request.Name);
            return Results.Created($"/products/{product.Id}", product);
        });

        app.Run();

        public sealed record CreateProduct(string Name);

        """;

    internal const string AppSettingsTemplate = """
        {
          "Logging": {
            "LogLevel": {
              "Default": "Information",
              "Microsoft.AspNetCore": "Warning"
            }
          },
          "AllowedHosts": "*"
        }

        """;

    internal const string AppSettingsDevelopmentTemplate = """
        {
          "Logging": {
            "LogLevel": {
              "Default": "Information",
              "Microsoft.AspNetCore": "Information"
            }
          }
        }

        """;

    internal const string LaunchSettingsTemplate = """
        {
          "$schema": "https://json.schemastore.org/launchsettings.json",
          "profiles": {
            "http": {
              "commandName": "Project",
              "dotnetRunMessages": true,
              "launchBrowser": false,
              "applicationUrl": "http://localhost:5080",
              "environmentVariables": {
                "ASPNETCORE_ENVIRONMENT": "Development"
              }
            }
          }
        }

        """;

    internal const string GitIgnoreTemplate = """
        bin/
        obj/
        .vs/
        *.user

        """;

    internal const string TailwindTarget = """
          <PropertyGroup>
            <TailwindVersion>v4.3.5</TailwindVersion>
          </PropertyGroup>

          <ItemGroup>
            <LaranetTailwindInputs Include="$(MSBuildProjectDirectory)/Styles/app.css" />
            <LaranetTailwindInputs Include="$(MSBuildProjectDirectory)/Views/**/*.cshtml" />
            <LaranetTailwindInputs Include="$(MSBuildProjectDirectory)/Routes/**/*.cs" />
          </ItemGroup>

          <Target Name="LaranetTailwindCss"
                  BeforeTargets="BeforeBuild"
                  Condition="'$(LaranetTailwindSkip)' != 'true' and '$(DesignTimeBuild)' != 'true'"
                  Inputs="@(LaranetTailwindInputs)"
                  Outputs="$(MSBuildProjectDirectory)/wwwroot/css/app.css">
            <Exec Command="bash &quot;$(MSBuildProjectDirectory)/scripts/tailwind.sh&quot;"
                  Condition="'$(OS)' == 'Unix'" />
            <Exec Command="powershell -NoProfile -ExecutionPolicy Bypass -File &quot;$(MSBuildProjectDirectory)/scripts/tailwind.ps1&quot;"
                  Condition="'$(OS)' == 'Windows_NT'" />
          </Target>
        """;

    internal const string ReadmeTemplate = """
        # {{ProjectName}}

        Project generated with [Laranet](https://github.com/TheJavaZ/Laranet).

        ## Getting started

        ```bash
        {{RunCommand}}
        ```
        {{Projects}}
        """;

    internal const string ProjectsSectionTemplate = """

        ## Projects

        {{ProjectList}}
        """;

    /// <summary>
    /// Gets the template names accepted on the command line.
    /// </summary>
    public static IReadOnlyList<string> Names => ProjectTemplateCatalog.Names;

    /// <summary>
    /// Parses a template name supplied on the command line.
    /// </summary>
    /// <param name="value">The template name, or <see langword="null"/> for the default.</param>
    /// <returns>The parsed template.</returns>
    /// <exception cref="CliException">The template name is not known.</exception>
    public static ProjectTemplate Parse(string? value) => ProjectTemplateCatalog.Parse(value);

    /// <summary>
    /// Determines whether a template generates more than one project.
    /// </summary>
    /// <param name="template">The project template.</param>
    /// <returns><see langword="true"/> for multi-project templates.</returns>
    public static bool IsMultiProject(ProjectTemplate template) =>
        ProjectTemplateCatalog.Resolve(template).IsMultiProject;

    /// <summary>
    /// Gets the SDK used by a single-project template.
    /// </summary>
    /// <param name="template">The project template.</param>
    /// <returns>The SDK name.</returns>
    public static string Sdk(ProjectTemplate template) =>
        ProjectTemplateCatalog.Resolve(template).Sdk;

    /// <summary>
    /// Builds the projects that compose a multi-project template.
    /// </summary>
    /// <param name="template">The project template.</param>
    /// <param name="projectName">The project folder name.</param>
    /// <param name="rootNamespace">The root namespace of the application.</param>
    /// <returns>The projects, in dependency order.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The template is not multi-project.</exception>
    public static IReadOnlyList<ProjectLayer> Layers(
        ProjectTemplate template,
        string projectName,
        string rootNamespace)
    {
        var definition = ProjectTemplateCatalog.Resolve(template);

        if (!definition.IsMultiProject)
        {
            throw new ArgumentOutOfRangeException(
                nameof(template),
                template,
                "The template does not generate multiple projects.");
        }

        return [.. definition.Layers.Select(layer => layer.Build(projectName, rootNamespace))];
    }

    /// <summary>
    /// Gets the host project path relative to the project root.
    /// </summary>
    /// <param name="template">The project template.</param>
    /// <param name="projectName">The project folder name.</param>
    /// <returns>The host project path, or <see langword="null"/> for single-project templates.</returns>
    public static string? HostProjectPath(ProjectTemplate template, string projectName)
    {
        var hostSuffix = ProjectTemplateCatalog.Resolve(template).HostFolderSuffix;

        return hostSuffix is null
            ? null
            : $"src/{projectName}.{hostSuffix}/{projectName}.{hostSuffix}.csproj";
    }

    /// <summary>
    /// Generates a project file for a single-project template.
    /// </summary>
    /// <param name="template">The project template.</param>
    /// <param name="projectName">The project folder name.</param>
    /// <param name="rootNamespace">The root namespace.</param>
    /// <param name="packages">The Laranet packages selected on the command line.</param>
    /// <param name="database">The database provider used by the generated project.</param>
    /// <returns>The project file content.</returns>
    public static string ProjectFile(
        ProjectTemplate template,
        string projectName,
        string rootNamespace,
        IReadOnlyList<string> packages,
        DatabaseProvider database)
    {
        var definition = ProjectTemplateCatalog.Resolve(template);
        var merged = new List<ProjectPackage>(definition.FrameworkPackages);

        if (definition.UsesDatabase)
        {
            var provider = DatabaseProviderCatalog.Resolve(database);
            merged.Add(new ProjectPackage(provider.PackageId, provider.PackageVersion));
        }

        var seen = new HashSet<string>(
            merged.Select(package => package.Id),
            StringComparer.OrdinalIgnoreCase);

        foreach (var package in packages)
        {
            if (seen.Add(package))
            {
                merged.Add(new ProjectPackage(package));
            }
        }

        return BuildProjectFile(
            definition.Sdk,
            rootNamespace,
            definition.IsExecutable,
            [],
            merged,
            definition.UsesUserSecrets
                ? CreateUserSecretsId(projectName, rootNamespace)
                : null,
            template == ProjectTemplate.Laranet ? TailwindTarget : null);
    }

    /// <summary>
    /// Generates the project file for a layer of a multi-project template.
    /// </summary>
    /// <param name="layer">The project layer.</param>
    /// <param name="packages">The Laranet packages to reference.</param>
    /// <returns>The project file content.</returns>
    public static string LayerProjectFile(
        ProjectLayer layer,
        IReadOnlyList<string> packages)
    {
        return BuildProjectFile(
            layer.Sdk,
            layer.RootNamespace,
            isExecutable: false,
            layer.ProjectReferences,
            [.. packages.Select(package => new ProjectPackage(package))]);
    }

    /// <summary>
    /// Generates the files owned by a single-project template, excluding settings files.
    /// </summary>
    /// <param name="template">The project template.</param>
    /// <param name="projectName">The project folder name.</param>
    /// <param name="rootNamespace">The root namespace of the application.</param>
    /// <param name="database">The database provider used by the generated project.</param>
    /// <returns>The relative paths and contents.</returns>
    public static IReadOnlyList<(string Path, string Content)> SingleProjectContents(
        ProjectTemplate template,
        string projectName,
        string rootNamespace,
        DatabaseProvider database)
    {
        var values = new ProjectGenerationValues(projectName, rootNamespace, Database: database);

        return
        [
            .. ProjectTemplateCatalog.Resolve(template).Files
                .Where(file => file.Include is null || file.Include(values))
                .Select(file => (file.Path, file.Content(values))),
        ];
    }

    /// <summary>
    /// Generates the files owned by one project of a multi-project template.
    /// </summary>
    /// <param name="template">The project template.</param>
    /// <param name="rootNamespace">The root namespace of the application.</param>
    /// <param name="layer">The project layer.</param>
    /// <returns>The relative paths and contents.</returns>
    public static IReadOnlyList<(string Path, string Content)> LayerContents(
        ProjectTemplate template,
        string rootNamespace,
        ProjectLayer layer)
    {
        var definition = ProjectTemplateCatalog.Resolve(template);
        var layerDefinition = definition.Layers
            .FirstOrDefault(candidate => candidate.Role == layer.Role)
            ?? throw new ArgumentOutOfRangeException(nameof(layer), layer, null);
        var values = new ProjectGenerationValues(layer.FolderName, rootNamespace, layer);

        return
        [
            .. layerDefinition.Files.Select(file => (file.Path, file.Content(values))),
        ];
    }

    /// <summary>
    /// Gets the application settings file content.
    /// </summary>
    /// <returns>The file content.</returns>
    public static string AppSettings()
    {
        return AppSettingsTemplate;
    }

    /// <summary>
    /// Gets the development application settings file content.
    /// </summary>
    /// <returns>The file content.</returns>
    public static string AppSettingsDevelopment()
    {
        return AppSettingsDevelopmentTemplate;
    }

    /// <summary>
    /// Gets the launch settings file content.
    /// </summary>
    /// <returns>The file content.</returns>
    public static string LaunchSettings()
    {
        return LaunchSettingsTemplate;
    }

    /// <summary>
    /// Gets the content of the generated .gitignore file.
    /// </summary>
    /// <returns>The file content.</returns>
    public static string GitIgnore(IReadOnlyList<string>? extraEntries = null)
    {
        if (extraEntries is null || extraEntries.Count == 0)
        {
            return GitIgnoreTemplate;
        }

        return GitIgnoreTemplate.TrimEnd('\n') + "\n" +
            string.Join('\n', extraEntries) + "\n";
    }

    /// <summary>
    /// Generates the content of the project README.
    /// </summary>
    /// <param name="projectName">The project folder name.</param>
    /// <param name="runCommand">The command that runs the host project.</param>
    /// <param name="layers">The generated projects, when the template has more than one.</param>
    /// <returns>The file content.</returns>
    public static string Readme(
        string projectName,
        string runCommand,
        IReadOnlyList<ProjectLayer>? layers = null)
    {
        var projects = layers is null
            ? string.Empty
            : ProjectsSectionTemplate.Replace(
                "{{ProjectList}}",
                string.Join(
                    '\n',
                    layers.Select(layer =>
                        $"- `src/{layer.FolderName}/{layer.FolderName}.csproj`")),
                StringComparison.Ordinal);

        return ReadmeTemplate
            .Replace("{{ProjectName}}", projectName, StringComparison.Ordinal)
            .Replace("{{RunCommand}}", runCommand, StringComparison.Ordinal)
            .Replace("{{Projects}}", projects, StringComparison.Ordinal);
    }

    /// <summary>
    /// Generates a solution file.
    /// </summary>
    /// <param name="projectPaths">The project paths relative to the solution.</param>
    /// <returns>The file content.</returns>
    public static string Solution(IEnumerable<string> projectPaths)
    {
        var lines = new List<string> { "<Solution>" };

        foreach (var projectPath in projectPaths)
        {
            lines.Add($"  <Project Path=\"{projectPath}\" />");
        }

        lines.Add("</Solution>");

        return string.Join('\n', lines) + "\n";
    }

    private static string BuildProjectFile(
        string sdk,
        string rootNamespace,
        bool isExecutable,
        IReadOnlyList<string> projectReferences,
        IReadOnlyList<ProjectPackage> packages,
        string? userSecretsId = null,
        string? extraProjectContent = null)
    {
        var lines = new List<string>
        {
            $"<Project Sdk=\"{sdk}\">",
            "",
            "  <PropertyGroup>",
            "    <TargetFramework>net10.0</TargetFramework>",
        };

        if (isExecutable)
        {
            lines.Add("    <OutputType>Exe</OutputType>");
        }

        lines.Add("    <Nullable>enable</Nullable>");
        lines.Add("    <ImplicitUsings>enable</ImplicitUsings>");
        lines.Add($"    <RootNamespace>{rootNamespace}</RootNamespace>");

        if (userSecretsId is not null)
        {
            lines.Add($"    <UserSecretsId>{userSecretsId}</UserSecretsId>");
        }

        lines.Add("  </PropertyGroup>");

        if (projectReferences.Count > 0)
        {
            lines.Add("");
            lines.Add("  <ItemGroup>");

            foreach (var reference in projectReferences)
            {
                lines.Add(
                    $"    <ProjectReference Include=\"../{reference}/{reference}.csproj\" />");
            }

            lines.Add("  </ItemGroup>");
        }

        if (packages.Count > 0)
        {
            lines.Add("");
            lines.Add("  <ItemGroup>");

            foreach (var package in packages)
            {
                var version = package.Version ?? LaranetVersion.Current;

                if (package.IncludeAssets is null && package.PrivateAssets is null)
                {
                    lines.Add(
                        $"    <PackageReference Include=\"{package.Id}\" Version=\"{version}\" />");
                    continue;
                }

                lines.Add(
                    $"    <PackageReference Include=\"{package.Id}\" Version=\"{version}\">");

                if (package.IncludeAssets is not null)
                {
                    lines.Add($"      <IncludeAssets>{package.IncludeAssets}</IncludeAssets>");
                }

                if (package.PrivateAssets is not null)
                {
                    lines.Add($"      <PrivateAssets>{package.PrivateAssets}</PrivateAssets>");
                }

                lines.Add("    </PackageReference>");
            }

            lines.Add("  </ItemGroup>");
        }

        if (extraProjectContent is not null)
        {
            lines.Add("");
            lines.Add(extraProjectContent);
        }

        lines.Add("");
        lines.Add("</Project>");

        return string.Join('\n', lines) + "\n";
    }

    private static string CreateUserSecretsId(string projectName, string rootNamespace)
    {
        // Derived from the project identity so regenerating the project keeps the same
        // identifier and does not orphan the secrets already stored under it.
        var hash = System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes($"{projectName}:{rootNamespace}"));

        return new Guid(hash.AsSpan(0, 16)).ToString();
    }

}
