namespace Laranet.Cli.Generation;

/// <summary>
/// Builds the file plan for a new project.
/// </summary>
internal sealed class ProjectPlanner : IGenerator
{
    /// <inheritdoc />
    public GenerationPlan Create(GenerationContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var settings = context.Settings?.Project
            ?? throw new CliException("Project generation settings are required.");

        return Create(
            context.Name,
            context.BaseNamespace,
            Path.Combine(context.OutputDirectory, context.Name),
            settings.Template,
            settings.Layout,
            settings.IncludeSolution,
            settings.Packages,
            settings.Database,
            settings.IncludeDockerCompose);
    }

    /// <summary>
    /// Creates the plan for a new project.
    /// </summary>
    /// <param name="projectName">The validated project folder name.</param>
    /// <param name="rootNamespace">The root namespace of the generated project.</param>
    /// <param name="projectDirectory">The absolute project or repository directory.</param>
    /// <param name="template">The project template.</param>
    /// <param name="layout">The directory structure to use.</param>
    /// <param name="includeSolution">Whether to create a solution in the project layout.</param>
    /// <param name="packages">The Laranet packages to reference.</param>
    /// <param name="database">The database provider used by the generated project.</param>
    /// <param name="includeDockerCompose">Whether to include Docker Compose files.</param>
    /// <returns>The generation plan.</returns>
    private static GenerationPlan Create(
        string projectName,
        string rootNamespace,
        string projectDirectory,
        ProjectTemplate template,
        ProjectLayout layout,
        bool includeSolution,
        IReadOnlyList<string> packages,
        DatabaseProvider database,
        bool includeDockerCompose)
    {
        return ProjectTemplates.IsMultiProject(template)
            ? CreateMultiProject(
                projectName,
                rootNamespace,
                projectDirectory,
                template,
                packages)
            : CreateSingleProject(
                projectName,
                rootNamespace,
                projectDirectory,
                template,
                layout,
                includeSolution,
                packages,
                database,
                includeDockerCompose);
    }

    private static GenerationPlan CreateSingleProject(
        string projectName,
        string rootNamespace,
        string projectDirectory,
        ProjectTemplate template,
        ProjectLayout layout,
        bool includeSolution,
        IReadOnlyList<string> packages,
        DatabaseProvider database,
        bool includeDockerCompose)
    {
        var isRepository = layout == ProjectLayout.Repository;
        var sourceDirectory = isRepository
            ? Path.Combine(projectDirectory, "src", projectName)
            : projectDirectory;
        var runCommand = isRepository
            ? $"dotnet run --project src/{projectName}/{projectName}.csproj"
            : "dotnet run";

        var definition = ProjectTemplateCatalog.Resolve(template);
        var files = new List<GeneratedFile>
        {
            new(
                Path.Combine(sourceDirectory, $"{projectName}.csproj"),
                ProjectTemplates.ProjectFile(
                    template,
                    projectName,
                    rootNamespace,
                    packages,
                    database)),
        };

        foreach (var (relativePath, content, bytes) in ProjectTemplates.SingleProjectContents(
            template,
            projectName,
            rootNamespace,
            database,
            includeDockerCompose))
        {
            files.Add(bytes is not null
                ? GeneratedFile.Binary(Path.Combine(sourceDirectory, relativePath), bytes)
                : new GeneratedFile(Path.Combine(sourceDirectory, relativePath), content));
        }

        if (!definition.OwnsProjectShell)
        {
            files.Add(new GeneratedFile(
                Path.Combine(projectDirectory, "README.md"),
                ProjectTemplates.Readme(projectName, runCommand)));
        }

        files.Add(new GeneratedFile(
            Path.Combine(projectDirectory, ".gitignore"),
            ProjectTemplates.GitIgnore(
                template == ProjectTemplate.Laranet
                    ? LaranetGitIgnoreEntries(database, includeDockerCompose)
                    : null)));

        if (template != ProjectTemplate.Console && !definition.OwnsProjectShell)
        {
            AddWebSettings(files, sourceDirectory);
        }

        if (includeSolution || isRepository)
        {
            var solutionDirectory = isRepository
                ? projectDirectory
                : Path.GetDirectoryName(projectDirectory) ?? projectDirectory;
            var projectPath = isRepository
                ? $"src/{projectName}/{projectName}.csproj"
                : $"{projectName}/{projectName}.csproj";

            files.Add(new GeneratedFile(
                Path.Combine(solutionDirectory, $"{projectName}.slnx"),
                ProjectTemplates.Solution([projectPath])));
        }

        return new GenerationPlan(projectName, files);
    }

    private static GenerationPlan CreateMultiProject(
        string projectName,
        string rootNamespace,
        string projectDirectory,
        ProjectTemplate template,
        IReadOnlyList<string> packages)
    {
        var layers = ProjectTemplates.Layers(template, projectName, rootNamespace);
        var files = new List<GeneratedFile>();

        foreach (var layer in layers)
        {
            var sourceDirectory = Path.Combine(
                projectDirectory,
                "src",
                layer.FolderName);

            files.Add(new GeneratedFile(
                Path.Combine(sourceDirectory, $"{layer.FolderName}.csproj"),
                ProjectTemplates.LayerProjectFile(
                    layer,
                    layer.IsHost ? packages : [])));

            foreach (var (relativePath, content) in ProjectTemplates.LayerContents(
                template,
                rootNamespace,
                layer))
            {
                files.Add(new GeneratedFile(
                    Path.Combine(sourceDirectory, relativePath),
                    content));
            }

            if (layer.IsHost)
            {
                AddWebSettings(files, sourceDirectory);
            }
        }

        var hostProjectPath = ProjectTemplates.HostProjectPath(template, projectName)!;

        files.Add(new GeneratedFile(
            Path.Combine(projectDirectory, "README.md"),
            ProjectTemplates.Readme(
                projectName,
                $"dotnet run --project {hostProjectPath}",
                layers)));
        files.Add(new GeneratedFile(
            Path.Combine(projectDirectory, ".gitignore"),
            ProjectTemplates.GitIgnore()));
        files.Add(new GeneratedFile(
            Path.Combine(projectDirectory, $"{projectName}.slnx"),
            ProjectTemplates.Solution(
                layers.Select(layer =>
                    $"src/{layer.FolderName}/{layer.FolderName}.csproj"))));

        return new GenerationPlan(projectName, files);
    }

    private static IReadOnlyList<string> LaranetGitIgnoreEntries(
        DatabaseProvider database,
        bool includeDockerCompose)
    {
        var entries = new List<string>
        {
            "Storage/*",
            "!Storage/.gitkeep",
        };

        if (includeDockerCompose)
        {
            entries.AddRange([".env", ".env.*", "!.env.example"]);
        }

        if (database == DatabaseProvider.Sqlite)
        {
            entries.Add("Database/*.db*");
        }

        return entries;
    }

    private static void AddWebSettings(
        List<GeneratedFile> files,
        string sourceDirectory)
    {
        files.Add(new GeneratedFile(
            Path.Combine(sourceDirectory, "appsettings.json"),
            ProjectTemplates.AppSettings()));
        files.Add(new GeneratedFile(
            Path.Combine(sourceDirectory, "appsettings.Development.json"),
            ProjectTemplates.AppSettingsDevelopment()));
        files.Add(new GeneratedFile(
            Path.Combine(sourceDirectory, "Properties", "launchSettings.json"),
            ProjectTemplates.LaunchSettings()));
    }
}
