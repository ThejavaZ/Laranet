namespace Laranet.Cli.Generation;

/// <summary>
/// One file produced by a project template, with a factory for its content.
/// </summary>
/// <param name="Path">The path relative to the project or layer directory.</param>
/// <param name="Content">Builds the file content from the generation values.</param>
/// <param name="Include">Optional predicate selecting when the file is generated.</param>
/// <param name="Bytes">Raw binary content when the file is not text.</param>
internal sealed record ProjectFileDefinition(
    string Path,
    Func<ProjectGenerationValues, string> Content,
    Func<ProjectGenerationValues, bool>? Include = null,
    byte[]? Bytes = null);

/// <summary>
/// A package reference emitted in a generated project file.
/// </summary>
/// <param name="Id">The NuGet package identifier.</param>
/// <param name="Version">
/// The explicit version, or <see langword="null"/> to use the CLI's own version.
/// </param>
/// <param name="IncludeAssets">Optional include-assets metadata.</param>
/// <param name="PrivateAssets">Optional private-assets metadata.</param>
internal sealed record ProjectPackage(
    string Id,
    string? Version = null,
    string? IncludeAssets = null,
    string? PrivateAssets = null);

/// <summary>
/// The values available to a project file factory.
/// </summary>
/// <param name="ProjectName">The project folder name.</param>
/// <param name="RootNamespace">The root namespace of the application.</param>
/// <param name="Layer">The layer, for multi-project templates.</param>
/// <param name="Database">The database provider used by the generated project.</param>
/// <param name="IncludeDockerCompose">Whether to include Docker Compose files.</param>
internal sealed record ProjectGenerationValues(
    string ProjectName,
    string RootNamespace,
    ProjectLayer? Layer = null,
    DatabaseProvider Database = DatabaseProvider.Sqlite,
    bool IncludeDockerCompose = true);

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
    /// Gets the packages the generated project always references.
    /// </summary>
    public IReadOnlyList<ProjectPackage> FrameworkPackages { get; init; } = [];

    /// <summary>
    /// Gets a value indicating whether the generated project declares a user-secrets
    /// identifier so secrets can be stored outside the repository.
    /// </summary>
    public bool UsesUserSecrets { get; init; }

    /// <summary>
    /// Gets a value indicating whether the template's files already include the
    /// README and web settings, so the planner must not add the generic ones.
    /// </summary>
    public bool OwnsProjectShell { get; init; }

    /// <summary>
    /// Gets a value indicating whether the generated project uses a database provider.
    /// </summary>
    public bool UsesDatabase { get; init; }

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
            [ProjectTemplate.Laranet] = new(
                ProjectTemplate.Laranet,
                "laranet",
                [],
                ProjectTemplates.WebSdk,
                IsExecutable: false,
                [
                    LaranetFile("Program.cs", "Program"),
                    LaranetFile("Config/DatabaseConfig.cs", "Config/DatabaseConfig"),
                    LaranetFile("Config/AuthenticationConfig.cs", "Config/AuthenticationConfig"),
                    LaranetFile("Config/JwtTokenService.cs", "Config/JwtTokenService"),
                    LaranetFile("Config/CorsConfig.cs", "Config/CorsConfig"),
                    LaranetFile("Config/RateLimitConfig.cs", "Config/RateLimitConfig"),
                    LaranetFile("Config/OpenApiConfig.cs", "Config/OpenApiConfig"),
                    LaranetFile("Config/UploadConfig.cs", "Config/UploadConfig"),
                    LaranetFile("Config/ServicesConfig.cs", "Config/ServicesConfig"),
                    LaranetFile("Config/MiddlewareConfig.cs", "Config/MiddlewareConfig"),
                    LaranetFile("Config/ValidationConfig.cs", "Config/ValidationConfig"),
                    LaranetFile("Common/Entity.cs", "Common/Entity"),
                    LaranetFile("Common/BaseViewModel.cs", "Common/BaseViewModel"),
                    LaranetFile("Common/Indexable.cs", "Common/Indexable"),
                    LaranetFile("Common/PagedQuery.cs", "Common/PagedQuery"),
                    LaranetFile("Routes/Api.cs", "Routes/Api"),
                    LaranetFile("Routes/Web.cs", "Routes/Web"),
                    LaranetFile(
                        "App/Middleware/ErrorHandlingMiddleware.cs",
                        "App/Middleware/ErrorHandlingMiddleware"),
                    LaranetFile(
                        "App/Middleware/ErrorPageRenderer.cs",
                        "App/Middleware/ErrorPageRenderer"),
                    LaranetFile("App/Models/User.cs", "App/Models/User"),
                    LaranetFile(
                        "App/Http/Controllers/HomeController.cs",
                        "App/Http/Controllers/HomeController"),
                    LaranetFile(
                        "App/Http/Controllers/AuthController.cs",
                        "App/Http/Controllers/AuthController"),
                    LaranetFile(
                        "App/Http/Controllers/UserController.cs",
                        "App/Http/Controllers/UserController"),
                    LaranetFile(
                        "App/Http/Controllers/AccountController.cs",
                        "App/Http/Controllers/AccountController"),
                    LaranetFile(
                        "App/Http/Controllers/UsersController.cs",
                        "App/Http/Controllers/UsersController"),
                    LaranetFile(
                        "App/Http/Controllers/SecurityController.cs",
                        "App/Http/Controllers/SecurityController"),
                    LaranetFile(
                        "App/Http/Controllers/PermissionsController.cs",
                        "App/Http/Controllers/PermissionsController"),
                    LaranetFile(
                        "App/Http/Controllers/RolesController.cs",
                        "App/Http/Controllers/RolesController"),
                    LaranetFile(
                        "App/Http/Requests/StoreUserRequest.cs",
                        "App/Http/Requests/StoreUserRequest"),
                    LaranetFile(
                        "App/Http/Requests/UpdateUserRequest.cs",
                        "App/Http/Requests/UpdateUserRequest"),
                    LaranetFile(
                        "App/Http/Validations/StoreUserRequestValidator.cs",
                        "App/Http/Validations/StoreUserRequestValidator"),
                    LaranetFile(
                        "App/Http/Validations/UpdateUserRequestValidator.cs",
                        "App/Http/Validations/UpdateUserRequestValidator"),
                    LaranetFile(
                        "App/Http/Contracts/UserResource.cs",
                        "App/Http/Contracts/UserResource"),
                    LaranetFile(
                        "App/Http/Repository/IUserRepository.cs",
                        "App/Http/Repository/IUserRepository"),
                    LaranetFile(
                        "App/Http/Repository/UserRepository.cs",
                        "App/Http/Repository/UserRepository"),
                    LaranetFile(
                        "App/Services/Interfaces/IUserService.cs",
                        "App/Services/Interfaces/IUserService"),
                    LaranetFile("App/Services/UserService.cs", "App/Services/UserService"),
                    LaranetFile("App/Services/ResetLinkSender.cs", "App/Services/ResetLinkSender"),
                    LaranetFile(
                        "App/Services/Interfaces/IResetLinkSender.cs",
                        "App/Services/Interfaces/IResetLinkSender"),
                    LaranetFile("Database/DbContexts/AppDbContext.cs", "Database/DbContexts/AppDbContext"),
                    LaranetUserConfigurationFile(),
                    LaranetFile(
                        "Database/Factories/AppDbContextFactory.cs",
                        "Database/Factories/AppDbContextFactory"),
                    LaranetFile("Database/Seeders/AdminSeeder.cs", "Database/Seeders/AdminSeeder"),
                    LaranetFile(
                        "Database/MariaDbHistoryRepository.cs",
                        "Database/MariaDbHistoryRepository",
                        include: values => values.Database == DatabaseProvider.MariaDb),
                    LaranetFile(
                        "Database/UserActiveColumnsInterceptor.cs",
                        "Database/UserActiveColumnsInterceptor",
                        include: values => values.Database is DatabaseProvider.MySql or DatabaseProvider.MariaDb),
                    LaranetMigrationFile(
                        "Database/Migrations/20261219215945_InitialCreate.cs",
                        "InitialCreate"),
                    LaranetMigrationFile(
                        "Database/Migrations/20261219215945_InitialCreate.Designer.cs",
                        "InitialCreate.Designer"),
                    LaranetMigrationFile(
                        "Database/Migrations/AppDbContextModelSnapshot.cs",
                        "AppDbContextModelSnapshot"),
                    LaranetFile("appsettings.json", "appsettings"),
                    LaranetFile("appsettings.Development.json", "appsettings.Development"),
                    LaranetFile("Properties/launchSettings.json", "launchSettings"),
                    LaranetFile("global.json", "global"),
                    LaranetFile(".config/dotnet-tools.json", "dotnet-tools"),
                    .. SharedViewFiles(),
                    LaranetFile("Views/Shared/_AuthLayout.cshtml", "Views/Shared/_AuthLayout.cshtml"),
                    LaranetFile("Views/Account/Login.cshtml", "Views/Account/Login.cshtml"),
                    LaranetFile("Views/Account/Register.cshtml", "Views/Account/Register.cshtml"),
                    LaranetFile(
                        "Views/Account/ForgotPassword.cshtml",
                        "Views/Account/ForgotPassword.cshtml"),
                    LaranetFile(
                        "Views/Account/ResetPassword.cshtml",
                        "Views/Account/ResetPassword.cshtml"),
                    LaranetFile("Views/Users/Index.cshtml", "Views/Users/Index.cshtml"),
                    LaranetFile("Views/Account/Profile.cshtml", "Views/Account/Profile.cshtml"),
                    LaranetFile("Views/Security/Logins.cshtml", "Views/Security/Logins.cshtml"),
                    LaranetFile("Views/Security/Tokens.cshtml", "Views/Security/Tokens.cshtml"),
                    LaranetFile("Views/Roles/Index.cshtml", "Views/Roles/Index.cshtml"),
                    LaranetFile(
                        "Views/Permissions/Index.cshtml",
                        "Views/Permissions/Index.cshtml"),
                    LaranetFile("Storage/.gitkeep", "Storage/gitkeep"),
                    LaranetFile(
                        "docker-compose.yml",
                        "Compose/compose",
                        include: values => values.IncludeDockerCompose,
                        tokenFactory: ComposeTokens),
                    LaranetFile(
                        ".env.example",
                        "Compose/env",
                        include: values => values.IncludeDockerCompose,
                        tokenFactory: values => EnvTokens(values, generateSecrets: false)),
                    LaranetFile(
                        ".env",
                        "Compose/env",
                        include: values => values.IncludeDockerCompose,
                        tokenFactory: values => EnvTokens(values, generateSecrets: true)),
                    LaranetFile("AGENTS.md", "agents"),
                    LaranetFile("Dockerfile", "Dockerfile"),
                    LaranetFile(".dockerignore", "dockerignore"),
                    LaranetFile(".github/workflows/ci.yml", "github-ci"),
                    LaranetFile("README.md", "README"),
                ],
                [])
            {
                FrameworkPackages =
                [
                    // Laranet.Mail stays optional per ADR-0024 (added by install:mail).
                    .. PackageCatalog.All
                        .Where(id => id != "Laranet.Mail")
                        .Select(id => new ProjectPackage(id)),
                    new ProjectPackage("FluentValidation.DependencyInjectionExtensions", "12.2.0"),
                    new ProjectPackage("Microsoft.AspNetCore.Authentication.JwtBearer", "10.0.16"),
                    new ProjectPackage("Microsoft.AspNetCore.Identity.EntityFrameworkCore", "10.0.16"),
                    new ProjectPackage("Microsoft.AspNetCore.OpenApi", "10.0.16"),
                    new ProjectPackage("Microsoft.EntityFrameworkCore", "10.0.16"),
                    new ProjectPackage(
                        "Microsoft.EntityFrameworkCore.Design",
                        "10.0.16",
                        IncludeAssets: "runtime; build; native; contentfiles; analyzers; buildtransitive",
                        PrivateAssets: "all"),
                    new ProjectPackage("Microsoft.OpenApi", "2.13.1"),
                    new ProjectPackage("Scalar.AspNetCore", "3.5.2"),
                    new ProjectPackage("Microsoft.Bcl.Cryptography", "10.0.16"),
                    new ProjectPackage("System.Security.Cryptography.Pkcs", "10.0.16"),
                ],
                UsesUserSecrets = true,
                OwnsProjectShell = true,
                UsesDatabase = true,
            },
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
                        values => TemplateRenderer.Render(
                            ProjectTemplates.MvcProgram,
                            ("{{Namespace}}", values.RootNamespace))),
                    new ProjectFileDefinition(
                        "Routes/Web.cs",
                        values => TemplateRenderer.Render(
                            TemplateResources.Laranet("Routes/Web"),
                            ("{{RootNamespace}}", values.RootNamespace))),
                    new ProjectFileDefinition(
                        "Routes/Api.cs",
                        values => TemplateRenderer.Render(
                            TemplateResources.Laranet("Routes/Api"),
                            ("{{RootNamespace}}", values.RootNamespace))),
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
                    new ProjectFileDefinition(
                        "Views/Home/Welcome.cshtml",
                        values => TemplateRenderer.Render(
                            ProjectTemplates.MvcWelcomeView,
                            ("{{ProjectName}}", values.ProjectName))),
                    new ProjectFileDefinition(
                        "Views/Home/Error.cshtml",
                        _ => ProjectTemplates.MvcErrorView),
                    LaranetFile("wwwroot/css/app.css", "wwwroot/css/app.css"),
                    LaranetFile("wwwroot/js/app.js", "wwwroot/js/app.js"),
                    LaranetFile("wwwroot/favicon.svg", "wwwroot/favicon.svg"),
                    LaranetBinaryFile("wwwroot/img/laranet-app-icon.png"),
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
            return ProjectTemplate.Laranet;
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

    private static ProjectFileDefinition LaranetFile(
        string path,
        string template,
        Func<ProjectGenerationValues, bool>? include = null,
        Func<ProjectGenerationValues, IReadOnlyDictionary<string, string>>? tokenFactory = null)
    {
        var content = TemplateResources.Laranet(template);

        return new ProjectFileDefinition(
            path,
            values => TemplateRenderer.Render(
                content,
                (tokenFactory ?? LaranetTokens)(values)),
            include);
    }

    private static ProjectFileDefinition[] SharedViewFiles() =>
    [
        LaranetFile("Views/_ViewImports.cshtml", "Views/_ViewImports.cshtml"),
        LaranetFile("Views/_ViewStart.cshtml", "Views/_ViewStart.cshtml"),
        LaranetFile("Views/Home/Welcome.cshtml", "Views/Home/Welcome.cshtml"),
        LaranetFile("Views/Home/Error.cshtml", "Views/Home/Error.cshtml"),
        LaranetFile("Views/Shared/_Layout.cshtml", "Views/Shared/_Layout.cshtml"),
        LaranetFile("Views/Shared/_Topbar.cshtml", "Views/Shared/_Topbar.cshtml"),
        LaranetFile("Views/Shared/_Sidebar.cshtml", "Views/Shared/_Sidebar.cshtml"),
        LaranetFile("Views/Shared/_Footer.cshtml", "Views/Shared/_Footer.cshtml"),
        LaranetFile("Views/Shared/_Toasts.cshtml", "Views/Shared/_Toasts.cshtml"),
        LaranetFile("Views/Shared/_Brand.cshtml", "Views/Shared/_Brand.cshtml"),
        LaranetFile(
            "Views/Shared/Components/UiModels.cs",
            "Views/Shared/Components/UiModels"),
        LaranetFile(
            "Views/Shared/Components/_Alert.cshtml",
            "Views/Shared/Components/_Alert.cshtml"),
        LaranetFile(
            "Views/Shared/Components/_Badge.cshtml",
            "Views/Shared/Components/_Badge.cshtml"),
        LaranetFile(
            "Views/Shared/Components/_Button.cshtml",
            "Views/Shared/Components/_Button.cshtml"),
        LaranetFile(
            "Views/Shared/Components/_EmptyState.cshtml",
            "Views/Shared/Components/_EmptyState.cshtml"),
        LaranetFile(
            "Views/Shared/Components/_Field.cshtml",
            "Views/Shared/Components/_Field.cshtml"),
        LaranetFile(
            "Views/Shared/Components/_ValidationSummary.cshtml",
            "Views/Shared/Components/_ValidationSummary.cshtml"),
        LaranetFile("Views/Shared/Components/_Avatar.cshtml", "Views/Shared/Components/_Avatar.cshtml"),
        LaranetFile("Views/Shared/Components/_Dialog.cshtml", "Views/Shared/Components/_Dialog.cshtml"),
        LaranetFile("Views/Shared/Components/_Overlay.cshtml", "Views/Shared/Components/_Overlay.cshtml"),
        LaranetFile("Views/Shared/Components/_Pagination.cshtml", "Views/Shared/Components/_Pagination.cshtml"),
        LaranetFile("Views/Shared/Components/_Select.cshtml", "Views/Shared/Components/_Select.cshtml"),
        LaranetFile("Views/Shared/Components/_Skeleton.cshtml", "Views/Shared/Components/_Skeleton.cshtml"),
        LaranetFile("Views/Shared/Components/_Stat.cshtml", "Views/Shared/Components/_Stat.cshtml"),
        LaranetFile("Views/Shared/Components/_Table.cshtml", "Views/Shared/Components/_Table.cshtml"),
        LaranetFile("wwwroot/css/app.css", "wwwroot/css/app.css"),
        LaranetFile("wwwroot/js/app.js", "wwwroot/js/app.js"),
        LaranetFile("wwwroot/favicon.svg", "wwwroot/favicon.svg"),
        LaranetBinaryFile("wwwroot/img/laranet-app-icon.png"),
    ];

    private static ProjectFileDefinition LaranetBinaryFile(string path)
    {
        var bytes = TemplateResources.Binary(path);

        return new ProjectFileDefinition(path, _ => string.Empty, Bytes: bytes);
    }

    private static IReadOnlyDictionary<string, string> ComposeTokens(
        ProjectGenerationValues values)
    {
        var tokens = new Dictionary<string, string>(LaranetTokens(values));
        var secrets = LaranetCompose.Create(
            values.Database,
            values.ProjectName,
            generateSecrets: true);
        var example = LaranetCompose.Create(
            values.Database,
            values.ProjectName,
            generateSecrets: false);

        tokens["ComposeDatabaseService"] = secrets.DatabaseService;
        tokens["ComposeDatabaseVolumes"] = secrets.DatabaseVolumes;
        tokens["ComposeDatabaseDependsOn"] = secrets.DatabaseDependsOn;
        tokens["ComposeAppEnvironment"] = secrets.AppDatabaseEnvironment;
        tokens["ComposeDefaultDependencies"] = secrets.DefaultDependencies;
        tokens["ComposeDbHostNote"] = secrets.DbHostNote;
        tokens["ComposeEnvDatabaseVariables"] = example.EnvDatabaseVariables;
        tokens["ComposeLocalConnectionString"] = example.LocalConnectionString;
        tokens["ComposeAuthSecret"] = example.AuthSecret;
        tokens["ComposeAdminPassword"] = example.AdminPassword;

        return tokens;
    }

    private static IReadOnlyDictionary<string, string> EnvTokens(
        ProjectGenerationValues values,
        bool generateSecrets)
    {
        var tokens = new Dictionary<string, string>(LaranetTokens(values));
        var compose = LaranetCompose.Create(
            values.Database,
            values.ProjectName,
            generateSecrets);

        tokens["ComposeEnvDatabaseVariables"] = compose.EnvDatabaseVariables;
        tokens["ComposeLocalConnectionString"] = compose.LocalConnectionString;
        tokens["ComposeDefaultDependencies"] = compose.DefaultDependencies;
        tokens["ComposeDbHostNote"] = compose.DbHostNote;
        tokens["ComposeAuthSecret"] = compose.AuthSecret;
        tokens["ComposeAdminPassword"] = compose.AdminPassword;

        return tokens;
    }

    private static ProjectFileDefinition LaranetUserConfigurationFile()
    {
        var filtered = TemplateResources.Laranet("Database/Configurations/UserConfiguration");
        var computed = TemplateResources.Laranet(
            "Database/Configurations/UserConfigurationComputed");

        return new ProjectFileDefinition(
            "Database/Configurations/UserConfiguration.cs",
            values =>
            {
                var provider = DatabaseProviderCatalog.Resolve(values.Database);
                var content = provider.UsesComputedActiveColumns ? computed : filtered;

                return TemplateRenderer.Render(content, LaranetTokens(values));
            });
    }

    private static ProjectFileDefinition LaranetMigrationFile(string path, string template)
    {
        return new ProjectFileDefinition(
            path,
            values =>
            {
                var provider = DatabaseProviderCatalog.Resolve(values.Database);
                var content = TemplateResources.Laranet(
                    $"Database/Migrations/{provider.MigrationVariant}/{template}");

                return TemplateRenderer.Render(content, LaranetTokens(values));
            });
    }

    private static IReadOnlyDictionary<string, string> LaranetTokens(
        ProjectGenerationValues values)
    {
        var provider = DatabaseProviderCatalog.Resolve(values.Database);

        return new Dictionary<string, string>
        {
            ["RootNamespace"] = values.RootNamespace,
            ["ProjectName"] = values.ProjectName,
            ["LaranetVersion"] = LaranetVersion.Current,
            ["DatabaseProviderName"] = provider.Name,
            ["DatabaseUseCall"] = provider.UseCall,
            ["DefaultConnectionString"] = DatabaseProviderCatalog.DefaultConnectionString(
                values.Database,
                values.ProjectName),
            ["ConnectionStringExample"] = DatabaseProviderCatalog.ConnectionExample(
                values.Database,
                values.ProjectName),
            ["SoftDeleteFilter"] = provider.FilteredIndexFilter,
            ["EnsureDatabaseDirectory"] = provider.EnsuresDatabaseDirectory
                ? "        // SQLite creates the file but not the directory; keep it under Database/.\n" +
                  "        Directory.CreateDirectory(Path.Combine(environment.ContentRootPath, \"Database\"));"
                : string.Empty,
            ["HistoryRepositoryUsings"] = values.Database switch
            {
                DatabaseProvider.MariaDb =>
                    $"\nusing {values.RootNamespace}.Database;\nusing Microsoft.EntityFrameworkCore.Migrations;",
                DatabaseProvider.MySql =>
                    $"\nusing {values.RootNamespace}.Database;",
                _ => string.Empty,
            },
            ["HistoryRepositoryOverride"] = values.Database == DatabaseProvider.MariaDb
                ? "\n                .ReplaceService<IHistoryRepository, MariaDbHistoryRepository>()"
                : string.Empty,
            ["ActiveColumnsInterceptor"] = values.Database is DatabaseProvider.MySql or DatabaseProvider.MariaDb
                ? "\n                .AddInterceptors(new UserActiveColumnsInterceptor())"
                : string.Empty,
        };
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
