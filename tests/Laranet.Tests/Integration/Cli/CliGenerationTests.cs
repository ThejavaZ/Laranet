using Laranet.Cli;
using Laranet.Tests.TestSupport;

namespace Laranet.Tests.Integration.Cli;

public class CliGenerationTests
{
    [Fact]
    public void MakeModel_ShouldGenerateModelFile()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:model",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var path = directory.GetPath("Models", "Product.cs");
        Assert.True(File.Exists(path));

        var content = File.ReadAllText(path);
        Assert.Contains("namespace Test.App.Models;", content);
        Assert.Contains("public class Product", content);
    }

    [Fact]
    public void MakeService_ShouldGenerateServiceFile()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:service",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var path = directory.GetPath("Services", "ProductService.cs");
        Assert.True(File.Exists(path));

        var content = File.ReadAllText(path);
        Assert.Contains("namespace Test.App.Services;", content);
        Assert.Contains("public sealed class ProductService", content);
    }

    [Fact]
    public void MakeService_ShouldNotDuplicateSuffix()
    {
        using var directory = new TemporaryDirectory();

        Run(
            "make:service",
            "ProductService",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.True(File.Exists(directory.GetPath("Services", "ProductService.cs")));
        Assert.False(File.Exists(directory.GetPath("Services", "ProductServiceService.cs")));
    }

    [Fact]
    public void MakeController_ShouldGenerateControllerFile()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:controller",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var path = directory.GetPath("Controllers", "ProductController.cs");
        Assert.True(File.Exists(path));

        var content = File.ReadAllText(path);
        Assert.Contains("using Microsoft.AspNetCore.Mvc;", content);
        Assert.Contains("namespace Test.App.Controllers;", content);
        Assert.Contains("[ApiController]", content);
        Assert.Contains("public sealed class ProductController : ControllerBase", content);
    }

    [Fact]
    public void MakeResource_ShouldGenerateRelatedFilesTogether()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:all",
            "product-category",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(directory.GetPath("Models", "ProductCategory.cs")));
        Assert.True(File.Exists(directory.GetPath("Services", "ProductCategoryService.cs")));
        Assert.True(File.Exists(directory.GetPath("Controllers", "ProductCategoryController.cs")));
    }

    [Fact]
    public void MakeCommand_ShouldInferNamespaceFromProject()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("Test.csproj"),
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <RootNamespace>Inferred.App</RootNamespace>
              </PropertyGroup>
            </Project>
            """);

        var result = Run(
            "make:model",
            "product",
            "--output",
            directory.Root);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(
            "namespace Inferred.App.Models;",
            File.ReadAllText(directory.GetPath("Models", "Product.cs")));
    }

    [Fact]
    public void MakeCommand_ShouldReturnError_WhenNamespaceCannotBeInferred()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:model",
            "product",
            "--output",
            directory.Root);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("Could not infer a namespace", result.Error);
        Assert.False(Directory.Exists(directory.GetPath("Models")));
    }

    [Fact]
    public void MakeCommand_ShouldPlaceFilesFlat_WhenRequested()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:model",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--flat");

        Assert.Equal(0, result.ExitCode);

        var path = directory.GetPath("Product.cs");
        Assert.True(File.Exists(path));

        var content = File.ReadAllText(path);
        Assert.Contains("namespace Test.App;", content);
        Assert.DoesNotContain("Test.App.Models", content);
    }

    [Fact]
    public void MakeCommand_ShouldRefuseToOverwriteExistingFiles()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.GetPath("Models", "Product.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "custom content");

        var result = Run(
            "make:model",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("already exists", result.Error);
        Assert.Equal("custom content", File.ReadAllText(path));
    }

    [Fact]
    public void MakeResource_ShouldNotWriteAnyFile_WhenAnyFileConflicts()
    {
        using var directory = new TemporaryDirectory();
        var modelPath = directory.GetPath("Models", "Product.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
        File.WriteAllText(modelPath, "custom content");

        var result = Run(
            "make:all",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(1, result.ExitCode);
        Assert.False(File.Exists(directory.GetPath("Services", "ProductService.cs")));
        Assert.False(File.Exists(directory.GetPath("Controllers", "ProductController.cs")));
    }

    [Fact]
    public void MakeResource_ShouldIntrospectExistingEntity_AndImportItsNamespace()
    {
        using var directory = new TemporaryDirectory();
        var modelPath = directory.GetPath("Models", "Widget.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(modelPath)!);
        File.WriteAllText(
            modelPath,
            """
            namespace Test.App.Models;

            public class Widget
            {
                public int Id { get; set; }

                public string Name { get; set; } = string.Empty;

                public DateTimeOffset CreatedAt { get; set; }
            }
            """);

        var result = Run(
            "make:resource",
            "Widget",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("detected existing entity", result.Output);

        var resource = File.ReadAllText(
            directory.GetPath("Contracts", "WidgetResource.cs"));

        Assert.Contains("using Test.App.Models;", resource);
        Assert.Contains("public int Id { get; init; }", resource);
        Assert.Contains("public string Name { get; init; }", resource);
        Assert.Contains("public DateTimeOffset CreatedAt { get; init; }", resource);
        Assert.Contains("Id = entity.Id", resource);
    }

    [Fact]
    public void MakeCommand_ShouldOverwrite_WhenForceIsRequested()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.GetPath("Models", "Product.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "custom content");

        var result = Run(
            "make:model",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--force");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("namespace Test.App.Models;", File.ReadAllText(path));
    }

    [Fact]
    public void MakeCommand_ShouldNotWriteFiles_WhenDryRunIsRequested()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:model",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("would create", result.Output);
        Assert.False(Directory.Exists(directory.GetPath("Models")));
    }

    [Fact]
    public void MakeCommand_ShouldCreateOutputDirectory()
    {
        using var directory = new TemporaryDirectory();
        var output = directory.GetPath("src", "Feature");

        var result = Run(
            "make:model",
            "product",
            "--output",
            output,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(Path.Combine(output, "Models", "Product.cs")));
    }

    [Fact]
    public void MakeCommand_ShouldReturnError_WhenNameIsInvalid()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:model",
            "123product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("not a valid name", result.Error);
    }

    [Fact]
    public void MakeCommand_ShouldReturnError_WhenNameIsMissing()
    {
        using var directory = new TemporaryDirectory();

        var result = Run("make:model", "--output", directory.Root);

        Assert.NotEqual(0, result.ExitCode);
    }

    [Fact]
    public void MakeMiddleware_ShouldGenerateMiddlewareFile()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:middleware",
            "request-logging",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var path = directory.GetPath("Middleware", "RequestLoggingMiddleware.cs");
        Assert.True(File.Exists(path));

        var content = File.ReadAllText(path);
        Assert.Contains("using Microsoft.AspNetCore.Http;", content);
        Assert.Contains("namespace Test.App.Middleware;", content);
        Assert.Contains("public sealed class RequestLoggingMiddleware", content);
        Assert.Contains("RequestDelegate _next", content);
        Assert.Contains("public async Task InvokeAsync(HttpContext context)", content);
        Assert.Contains("await _next(context);", content);
    }

    [Fact]
    public void MakeMiddleware_ShouldNotDuplicateSuffix()
    {
        using var directory = new TemporaryDirectory();

        Run(
            "make:middleware",
            "AuthMiddleware",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.True(File.Exists(directory.GetPath("Middleware", "AuthMiddleware.cs")));
        Assert.False(File.Exists(directory.GetPath("Middleware", "AuthMiddlewareMiddleware.cs")));
    }

    [Fact]
    public void MakeRepository_ShouldGenerateRepositoryFile()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:repository",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var path = directory.GetPath("Repositories", "ProductRepository.cs");
        Assert.True(File.Exists(path));

        var content = File.ReadAllText(path);
        Assert.Contains("namespace Test.App.Repositories;", content);
        Assert.Contains("public sealed class ProductRepository", content);
        Assert.Contains("Use it only when the abstraction is justified.", content);
    }

    [Fact]
    public void MakeRepository_ShouldNotDuplicateSuffix()
    {
        using var directory = new TemporaryDirectory();

        Run(
            "make:repository",
            "ProductRepository",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.True(File.Exists(directory.GetPath("Repositories", "ProductRepository.cs")));
        Assert.False(File.Exists(directory.GetPath("Repositories", "ProductRepositoryRepository.cs")));
    }

    [Fact]
    public void MakeCommand_ShouldGeneratePlainRecordAndOptionalHandler()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:command",
            "create-order",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--with-handler");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(
            "public sealed record CreateOrderCommand;",
            File.ReadAllText(directory.GetPath("Commands", "CreateOrderCommand.cs")));
        Assert.Contains(
            "public sealed class CreateOrderCommandHandler",
            File.ReadAllText(directory.GetPath("Handlers", "CreateOrderCommandHandler.cs")));
        Assert.DoesNotContain("MediatR", result.Output);
    }

    [Fact]
    public void MakeQuery_ShouldGenerateMediatRContracts()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:query",
            "find-order",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--mediator",
            "mediatr",
            "--with-handler");

        Assert.Equal(0, result.ExitCode);

        var query = File.ReadAllText(directory.GetPath("Queries", "FindOrderQuery.cs"));
        var handler = File.ReadAllText(
            directory.GetPath("Handlers", "FindOrderQueryHandler.cs"));

        Assert.Contains("using MediatR;", query);
        Assert.Contains("IRequest<object?>", query);
        Assert.Contains("IRequestHandler<FindOrderQuery, object?>", handler);
    }

    [Fact]
    public void MakeQuery_ShouldGenerateWolverineContracts()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:query",
            "find-order",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--mediator",
            "wolverine");

        Assert.Equal(0, result.ExitCode);

        var query = File.ReadAllText(directory.GetPath("Queries", "FindOrderQuery.cs"));

        Assert.Contains("using Wolverine;", query);
        Assert.Contains("IQuery<object?>", query);
    }

    [Fact]
    public void MakeCommand_ShouldUseStandardProfileAndGenerateTests()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:command",
            "create-order",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--profile",
            "standard",
            "--with-tests");

        Assert.Equal(0, result.ExitCode);
        Assert.True(
            File.Exists(directory.GetPath(
                "Application",
                "Commands",
                "CreateOrderCommand.cs")));
        Assert.True(
            File.Exists(directory.GetPath(
                "Application",
                "Tests",
                "Commands",
                "CreateOrderCommandTests.cs")));

        var test = File.ReadAllText(
            directory.GetPath(
                "Application",
                "Tests",
                "Commands",
                "CreateOrderCommandTests.cs"));
        Assert.Contains("using Test.App.Application.Commands;", test);
    }

    [Fact]
    public void MakeHandler_ShouldInferCommandFromName()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:handler",
            "CreateOrderCommand",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--profile",
            "clean");

        Assert.Equal(0, result.ExitCode);
        Assert.True(
            File.Exists(directory.GetPath(
                "Application",
                "Features",
                "Handlers",
                "CreateOrderCommandHandler.cs")));
    }

    [Fact]
    public void MakeHandler_ShouldRejectNameWithoutCommandOrQuerySuffix()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:handler",
            "CreateOrder",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("must end with Command", result.Error);
    }

    [Fact]
    public void MakeCommand_ShouldRefuseConflictsAndSupportForce()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.GetPath("Commands", "CreateOrderCommand.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "custom content");

        var conflict = Run(
            "make:command",
            "create-order",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(1, conflict.ExitCode);
        Assert.Equal("custom content", File.ReadAllText(path));

        var forced = Run(
            "make:command",
            "create-order",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--force");

        Assert.Equal(0, forced.ExitCode);
        Assert.Contains("CreateOrderCommand", File.ReadAllText(path));
    }

    [Fact]
    public void MakeDbContext_ShouldGenerateContextConfigurationsAndFactory()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:dbcontext",
            "catalog",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--provider",
            "sqlite",
            "--entities",
            "product,order");

        Assert.Equal(0, result.ExitCode);
        Assert.True(
            File.Exists(directory.GetPath("DbContexts", "CatalogContext.cs")));
        Assert.True(
            File.Exists(directory.GetPath("Configurations", "Catalog", "ProductConfiguration.cs")));
        Assert.True(
            File.Exists(directory.GetPath("Configurations", "Catalog", "OrderConfiguration.cs")));
        Assert.True(
            File.Exists(directory.GetPath("Factories", "CatalogContextFactory.cs")));

        var context = File.ReadAllText(
            directory.GetPath("DbContexts", "CatalogContext.cs"));
        var factory = File.ReadAllText(
            directory.GetPath("Factories", "CatalogContextFactory.cs"));

        Assert.Contains("DbSet<Product> Products", context);
        Assert.Contains("ApplyConfigurationsFromAssembly", context);
        Assert.Contains("IDesignTimeDbContextFactory<CatalogContext>", factory);
        Assert.Contains("UseSqlite", factory);
    }

    [Theory]
    [InlineData("sqlserver", "UseSqlServer")]
    [InlineData("postgres", "UseNpgsql")]
    [InlineData("mysql", "UseMySql")]
    [InlineData("sqlite", "UseSqlite")]
    public void MakeDbContext_ShouldEmitSelectedProvider(
        string provider,
        string expectedMethod)
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:dbcontext",
            "catalog",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--provider",
            provider);

        Assert.Equal(0, result.ExitCode);
        Assert.Contains(
            expectedMethod,
            File.ReadAllText(directory.GetPath("Factories", "CatalogContextFactory.cs")));
    }

    [Fact]
    public void MakeDbContext_ShouldRejectUnknownProvider()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:dbcontext",
            "catalog",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--provider",
            "oracle");

        Assert.Equal(1, result.ExitCode);
        Assert.Contains("provider must be one of", result.Error);
    }

    [Fact]
    public void MakeConfig_ShouldGenerateOptionsAndNativeRegistration()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:config",
            "database",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var options = File.ReadAllText(
            directory.GetPath("Configuration", "DatabaseOptions.cs"));
        var registration = File.ReadAllText(
            directory.GetPath(
                "Configuration",
                "DatabaseServiceCollectionExtensions.cs"));

        Assert.Contains("public const string SectionName = \"Database\";", options);
        Assert.Contains("init;", options);
        Assert.Contains("AddOptions<DatabaseOptions>()", registration);
        Assert.Contains("Bind(configuration.GetSection(DatabaseOptions.SectionName))", registration);
        Assert.Contains("ValidateDataAnnotations()", registration);
        Assert.Contains("ValidateOnStart()", registration);
    }

    [Fact]
    public void MakeConfig_ShouldBindRepeatedSections()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:config",
            "database",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--section",
            "Database",
            "--section",
            "Database:ReadOnly");

        Assert.Equal(0, result.ExitCode);

        var options = File.ReadAllText(
            directory.GetPath("Configuration", "DatabaseOptions.cs"));
        var registration = File.ReadAllText(
            directory.GetPath(
                "Configuration",
                "DatabaseServiceCollectionExtensions.cs"));

        Assert.Contains(
            "DatabaseReadOnlySectionName = \"Database:ReadOnly\"",
            options);
        Assert.Contains(
            "AddOptions<DatabaseOptions>(\"Database:ReadOnly\")",
            registration);
        Assert.Contains(
            "configuration.GetSection(DatabaseOptions.DatabaseReadOnlySectionName)",
            registration);
    }

    [Fact]
    public void MakeDbContext_ShouldSupportFlatAndDryRun()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:dbcontext",
            "catalog",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--flat",
            "--dry-run");

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("would create CatalogContext.cs", result.Output);
        Assert.False(File.Exists(directory.GetPath("CatalogContext.cs")));
        Assert.False(Directory.Exists(directory.GetPath("DbContexts")));
    }

    [Fact]
    public void MakeConfig_ShouldRefuseConflictsAndSupportForce()
    {
        using var directory = new TemporaryDirectory();
        var path = directory.GetPath("Configuration", "DatabaseOptions.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "custom content");

        var conflict = Run(
            "make:config",
            "database",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(1, conflict.ExitCode);
        Assert.Equal("custom content", File.ReadAllText(path));

        var forced = Run(
            "make:config",
            "database",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App",
            "--force");

        Assert.Equal(0, forced.ExitCode);
        Assert.Contains("SectionName", File.ReadAllText(path));
    }

    [Fact]
    public void MakeResource_ShouldNotGenerateOptionalFiles()
    {
        using var directory = new TemporaryDirectory();

        Run(
            "make:all",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.False(File.Exists(directory.GetPath("Middleware", "ProductMiddleware.cs")));
        Assert.False(File.Exists(directory.GetPath("Repositories", "ProductRepository.cs")));
    }

    [Fact]
    public void MakeController_ShouldGenerateApiActionConventionsByDefault()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:controller",
            "product",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(directory.GetPath("Controllers", "ProductController.cs"));

        foreach (var action in new[] { "Index", "Show", "Store", "Update", "Destroy" })
        {
            Assert.Contains($"IActionResult {action}(", content);
        }

        Assert.Contains("[ApiController]", content);
    }

    [Fact]
    public void MakeController_ShouldGenerateMvcActionConventions()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:controller",
            "product",
            "--profile",
            "mvc",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(directory.GetPath("Controllers", "ProductController.cs"));

        foreach (var action in new[] { "Index", "Show", "Create", "Store", "Edit", "Update", "Destroy" })
        {
            Assert.Contains($"IActionResult {action}(", content);
        }

        Assert.Contains("public sealed class ProductController : Controller", content);
        Assert.DoesNotContain("[ApiController]", content);
    }

    [Fact]
    public void MakeController_ShouldRejectUnknownProfile()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:controller",
            "product",
            "--profile",
            "invalid",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("not a known controller profile", result.Error);
    }

    [Fact]
    public void MakeService_ShouldGenerateInterfaceWhenRequested()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:service",
            "product",
            "--interface",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var contract = File.ReadAllText(
            directory.GetPath("Services", "Interfaces", "IProductService.cs"));
        Assert.Contains("namespace Test.App.Services.Interfaces;", contract);
        Assert.Contains("public interface IProductService", contract);

        var implementation = File.ReadAllText(
            directory.GetPath("Services", "ProductService.cs"));
        Assert.Contains("using Test.App.Services.Interfaces;", implementation);
        Assert.Contains("public sealed class ProductService : IProductService", implementation);
    }

    [Fact]
    public void MakeRepository_ShouldGenerateInterfaceWhenRequested()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:repository",
            "product",
            "--interface",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var contract = File.ReadAllText(
            directory.GetPath("Repositories", "IProductRepository.cs"));
        Assert.Contains("public interface IProductRepository", contract);

        var implementation = File.ReadAllText(
            directory.GetPath("Repositories", "ProductRepository.cs"));
        Assert.Contains("public sealed class ProductRepository : IProductRepository", implementation);
    }

    [Fact]
    public void MakeQuery_ShouldGenerateHttpListQueryWhenRequested()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:query",
            "Product",
            "--list",
            "--fields",
            "IsActive:bool,MinPrice:decimal",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(
            directory.GetPath("App", "Http", "Queries", "ProductQuery.cs"));

        Assert.Contains("namespace Test.App.App.Http.Queries;", content);
        Assert.Contains("public class ProductQuery", content);
        Assert.Contains("public const int MaxPageSize", content);
        Assert.Contains("public bool? IsActive { get; set; }", content);
        Assert.Contains("public decimal? MinPrice { get; set; }", content);
        Assert.Contains("STUB — replace", content);
    }

    [Fact]
    public void MakeQuery_ShouldExtendPagedQueryInsideLaranetProject()
    {
        using var directory = new TemporaryDirectory();
        CreateLaranetLayout(directory);

        var result = Run(
            "make:query",
            "Product",
            "--list",
            "--fields",
            "IsActive:bool",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var content = File.ReadAllText(
            directory.GetPath("App", "Http", "Queries", "ProductQuery.cs"));

        Assert.Contains("using Test.App.Common;", content);
        Assert.Contains("public class ProductQuery : PagedQuery", content);
        Assert.Contains("public bool? IsActive { get; set; }", content);

        // Paging comes from Common/PagedQuery; it must not be redeclared.
        Assert.DoesNotContain("public const int MaxPageSize", content);
    }

    [Fact]
    public void MakeQueryList_ShouldRejectCqrsOptions()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:query",
            "Product",
            "--list",
            "--with-handler",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains("--list cannot be combined with --with-handler", result.Error);
    }

    private static void CreateLaranetLayout(TemporaryDirectory directory)
    {
        Directory.CreateDirectory(directory.GetPath("Config"));
        Directory.CreateDirectory(directory.GetPath("App"));
        File.WriteAllText(directory.GetPath("Config", "DatabaseConfig.cs"), string.Empty);
        File.WriteAllText(directory.GetPath("Test.App.csproj"), "<Project />");
    }

    [Fact]
    public void MakeDbContext_ShouldGenerateIsolatedRegistrationFactoryAndConfigurations()
    {
        using var directory = new TemporaryDirectory();

        var result = Run(
            "make:dbcontext",
            "audit",
            "--provider",
            "postgres",
            "--connection",
            "AuditDb",
            "--entities",
            "EventLog",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var context = File.ReadAllText(directory.GetPath("DbContexts", "AuditContext.cs"));
        Assert.Contains("Test.App.Configurations.Audit", context);
        Assert.Contains("DbSet<EventLog>", context);

        var registration = File.ReadAllText(
            directory.GetPath("Configuration", "AuditDatabaseConfig.cs"));
        Assert.Contains("public static class AuditDatabaseConfig", registration);
        Assert.Contains("AddAuditDatabaseConfiguration", registration);
        Assert.Contains("GetConnectionString(\"AuditDb\")", registration);
        Assert.Contains("AddDbContext<AuditContext>", registration);

        var factory = File.ReadAllText(directory.GetPath("Factories", "AuditContextFactory.cs"));
        Assert.Contains("IDesignTimeDbContextFactory<AuditContext>", factory);
        Assert.Contains("ConnectionStrings__AuditDb", factory);

        var configuration = File.ReadAllText(
            directory.GetPath("Configurations", "Audit", "EventLogConfiguration.cs"));
        Assert.Contains("namespace Test.App.Configurations.Audit;", configuration);
    }

    [Fact]
    public void MakeDbContext_ShouldAddProviderPackageOnce()
    {
        using var directory = new TemporaryDirectory();
        var projectFile = directory.GetPath("App.csproj");
        File.WriteAllText(
            projectFile,
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <ItemGroup>\n" +
            "    <PackageReference Include=\"Microsoft.EntityFrameworkCore.Sqlite\" Version=\"10.0.16\" />\n" +
            "  </ItemGroup>\n" +
            "</Project>\n");

        var arguments = new[]
        {
            "make:dbcontext", "audit", "--provider", "postgres",
            "--output", directory.Root, "--namespace", "Test.App",
        };

        Assert.Equal(0, Run(arguments).ExitCode);
        Assert.Equal(0, Run([.. arguments, "--force"]).ExitCode);

        var content = File.ReadAllText(projectFile);

        Assert.Equal(
            1,
            content.Split("Npgsql.EntityFrameworkCore.PostgreSQL", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void MakeDbContext_ShouldUseMySqlProviderOfTheTargetProject()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <ItemGroup>\n" +
            "    <PackageReference Include=\"MySql.EntityFrameworkCore\" Version=\"10.0.12\" />\n" +
            "  </ItemGroup>\n" +
            "</Project>\n");

        var result = Run(
            "make:dbcontext",
            "audit",
            "--provider",
            "mysql",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var factory = File.ReadAllText(directory.GetPath("Factories", "AuditContextFactory.cs"));
        var registration = File.ReadAllText(
            directory.GetPath("Configuration", "AuditDatabaseConfig.cs"));

        Assert.Contains("UseMySQL(connectionString)", factory);
        Assert.Contains("UseMySQL(connectionString)", registration);
        Assert.Contains("MySql.EntityFrameworkCore", File.ReadAllText(directory.GetPath("App.csproj")));
    }

    [Fact]
    public void MakeDbContext_ShouldIncludeLaranetConventions_WhenProjectReferencesThem()
    {
        using var directory = new TemporaryDirectory();
        File.WriteAllText(
            directory.GetPath("App.csproj"),
            "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n" +
            "  <ItemGroup>\n" +
            "    <PackageReference Include=\"Laranet.EntityFrameworkCore\" Version=\"0.4.9\" />\n" +
            "  </ItemGroup>\n" +
            "</Project>\n");

        var result = Run(
            "make:dbcontext",
            "audit",
            "--provider",
            "sqlite",
            "--output",
            directory.Root,
            "--namespace",
            "Test.App");

        Assert.Equal(0, result.ExitCode);

        var registration = File.ReadAllText(
            directory.GetPath("Configuration", "AuditDatabaseConfig.cs"));

        Assert.Contains("using Laranet.EntityFrameworkCore.Extensions;", registration);
        Assert.Contains(".AddLaranetAuditing()", registration);
        Assert.Contains(".AddLaranetSoftDelete()", registration);
    }

    private static CommandResult Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = CliApplication.Execute(args, output, error);

        return new CommandResult(exitCode, output.ToString(), error.ToString());
    }

    private sealed record CommandResult(int ExitCode, string Output, string Error);
}
