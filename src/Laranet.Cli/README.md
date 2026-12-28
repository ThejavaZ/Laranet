# Laranet.Cli

Command-line project creation and code generation for Laranet applications.

The CLI generates normal, editable C# files. It does not add runtime metadata,
attributes, or hidden configuration to your project.

## Installation

Install it as a global .NET tool:

```bash
dotnet tool install --global Laranet.Cli
```

Or pin it to a repository with a local tool manifest:

```bash
dotnet new tool-manifest
dotnet tool install --local Laranet.Cli
```

## Create a project

```bash
laranet new my-api
```

This creates a Minimal API project in `./my-api`:

```text
my-api/
├── .gitignore
├── appsettings.Development.json
├── appsettings.json
├── my-api.csproj
├── Program.cs
├── Properties/launchSettings.json
└── README.md
```

Then run it:

```bash
cd my-api
dotnet run
```

### Project templates

| Template | Structure | Use it for |
| --- | --- | --- |
| `laranet` (default) | One Web SDK project with `Config/`, Identity + JWT, EF Core with an initial migration, policies, a Laranet welcome page, and stub domain classes marked `STUB — replace`. SQLite is the default database (`Database/<name>.db`); SQL Server, PostgreSQL, MySQL, and MariaDB are selectable. | The full application architecture. |
| `minimal-api` | One Web SDK project; endpoints in `Program.cs`. | Small HTTP services and APIs. |
| `mvc` | One Web SDK project with `Controllers/` and Razor views in `Views/`, including the Laranet welcome page and 404/500 pages. | Server-rendered pages and traditional web applications. |
| `layered` | `Domain`, `Application`, `Infrastructure`, and `Web` projects with real project references. | Business applications that benefit from explicit layer boundaries. |
| `hexagonal` | The same four projects, with `Ports/` in the application layer and `Adapters/` in the infrastructure layer. | Systems where ports and adapters represent a real boundary. |
| `modular` | One Web SDK project with feature folders under `Features/`. | Applications organized by feature without separate projects. |
| `console` | One executable project with no ASP.NET Core files. | Command-line tools and background utilities. |

```bash
laranet new my-web --template mvc
laranet new my-service --template layered
laranet new my-tool --template console
```

The CLI also accepts `minimal` and the older `webapi` and `web-api` names as
aliases for `minimal-api`.

The `console` template creates:

```text
my-tool/
├── .gitignore
├── my-tool.csproj
├── Program.cs
└── README.md
```

`layered` and `hexagonal` always create a solution and place their projects under
`src/`:

```text
my-service/
├── .gitignore
├── README.md
├── my-service.slnx
└── src/
    ├── my-service.Domain/
    ├── my-service.Application/
    ├── my-service.Infrastructure/
    └── my-service.Web/
```

The `Web` project is the runnable host. In multi-project templates, `--layout` and
`--sln` do not change the structure because the solution is always required, and
the `--with` option adds package references to the host project.

Each template keeps only what it promises:

- `laranet` is the full architecture. `laranet new my-api --template minimal-api`
  opts into the bare project; nothing is replaced implicitly. Both `laranet` and `mvc`
  generate the same `Views/Home/Welcome.cshtml`; `Routes/Web.cs` maps the conventional
  web route and `Routes/Api.cs` maps attribute-routed API controllers.
- `minimal-api` adds no controllers, views, or layer projects.
- `mvc` uses controllers and Razor views; it is not an API-first template.
- `layered` separates the domain, application, infrastructure, and host projects,
  without adding CQRS, mediator, repositories, or unit-of-work types.
- `hexagonal` uses the same projects with explicit ports and adapters. Choose it
  only when that boundary solves a real problem; otherwise `layered` or
  `minimal-api` is simpler.
- `modular` enforces feature boundaries by convention rather than by project
  references.
- `console` has no ASP.NET Core configuration or web SDK.

### Project options

| Option | Description |
| --- | --- |
| `-o`, `--output <dir>` | Directory where the project folder is created. Defaults to the current directory. |
| `-n`, `--namespace <ns>` | Root namespace. Derived from the project name by default. |
| `-t`, `--template <name>` | `laranet` (default), `minimal-api`, `mvc`, `layered`, `hexagonal`, `modular`, or `console`. |
| `-l`, `--layout <name>` | `project` (default) or `repository`. Applies to single-project templates. |
| `-d`, `--database <provider>` | Database provider for templates that use a database: `sqlite` (default), `sqlserver`, `postgres`, `mysql`, or `mariadb`. |
| `--sln` | Creates a `<name>.slnx` solution in the `project` layout. Multi-project templates always create one. |
| `--with <packages>` | Laranet packages to reference, comma-separated or repeated: `core`, `data`, `efcore`, `aspnetcore`, `validation`, `http`, `admin`, `admin-aspnetcore`, `admin-efcore`. A full package identifier is also accepted. The `laranet` template already references every Laranet package, so extra selections are deduplicated. |
| `-f`, `--force` | Writes into an existing non-empty directory and overwrites generated files. |
| `--dry-run` | Shows the files that would be generated without writing them. |
| `-i`, `--interactive` | Prompts for missing values and overwrite confirmation. |

The project folder keeps the name you pass, while the root namespace is
normalized to PascalCase: `laranet new my-api` creates the `my-api` folder with
the `MyApi` namespace.

Generators detect a `laranet` project and use its layout: `make:model Product` writes
`App/Models/Product.cs`, `make:controller Product` writes
`App/Http/Controllers/ProductController.cs`, and `make:dbcontext Store` writes
`Database/DbContexts/StoreContext.cs`. Short aliases are available for the common
ones: `mm` (`make:model`), `ms`, `mc`, `mcr` (`make:crud`), `mr` and `mrepo`. A mistyped
option such as `-mcr` suggests `laranet mcr <name>` instead of failing silently.

The `laranet` template defaults to SQLite and generates `Database/<name>.db` when
the app runs, so it works without a server. Use `--database sqlserver`, `postgres`,
`mysql`, or `mariadb` for another provider; the generated project pins the matching
EF Core provider package, migration, and connection string example. MySQL and
MariaDB enforce active-row uniqueness through nullable active columns maintained by
a `SaveChangesInterceptor`, because those engines do not support partial indexes.

Requested package references use the same version as the CLI. In multi-project
templates they are added to the `Web` host project.

### Project layouts

`--layout project` (default) keeps everything inside the project folder:

```text
my-api/
├── .gitignore
├── appsettings.Development.json
├── appsettings.json
├── my-api.csproj
├── Program.cs
├── Properties/launchSettings.json
└── README.md
```

`--layout repository` prepares a repository with the project under `src/` and a
solution at the root:

```text
my-api/
├── .gitignore
├── README.md
├── my-api.slnx
└── src/
    └── my-api/
        ├── appsettings.Development.json
        ├── appsettings.json
        ├── my-api.csproj
        ├── Program.cs
        └── Properties/launchSettings.json
```

The `repository` layout always creates the solution. Add `--sln` to the
`project` layout when you want one too. `layered` and `hexagonal` already use
the repository shape because they need a solution to build their projects
together.

## Route list

`laranet route:list` reads the route declarations in `Routes/Web.cs` and
`Routes/Api.cs` and prints the HTTP method, full path (including group prefixes),
endpoint name, and source file. It does not build or start the application.

```bash
laranet route:list
laranet route:list --path src/MyApp --json
```

The reader understands `Route.Get/Post/Put/Patch/Delete`, `Route.Group`, native
`MapGet`-style calls, `MapControllerRoute`, and `[Http...]` attributes. Patterns built
dynamically at runtime are not reported.

## Doctor

`laranet doctor` checks a project without modifying it:

```bash
laranet doctor
laranet doctor --path src/MyApp --json
```

Deterministic rules report circular project references, unsupported target
frameworks, unsupported Laranet or EF Core versions, and duplicate top-level
type declarations that indicate generated-file conflicts.

Generated applications are also checked for configuration that would prevent
startup: the connection string, the JWT secret length, the seed password when
seeding is enabled, the user-secrets identifier, and the pinned `dotnet-ef` tool.
Values are resolved from `appsettings.json`, user-secrets, and environment
variables, in that order of precedence. Missing connection strings or secrets are
errors; a missing secrets ID or tool manifest is a warning.

Three source heuristics are opt-in because they cannot prove architectural intent:

```bash
laranet doctor \
  --check-pagination \
  --check-controller-dbcontext \
  --check-dto-entities \
  --strict
```

The pagination heuristic looks for endpoint mappings that materialize a query
without `Paginate` or `Take`. The controller rule reports direct `DbContext`
references, and the DTO rule reports properties whose types are model entities.
Warnings return exit code `0` by default; `--strict` returns `1` for warnings.
Errors always return `1`. Invalid paths and unreadable project files return `2`.

Use `--json` for automation. The JSON report contains `diagnostics`,
`errorCount`, `warningCount`, and `exitCode`. Diagnostic codes are:

| Code | Meaning |
| --- | --- |
| `LARANET001` | Missing project reference |
| `LARANET002` | Circular project reference |
| `LARANET003` | Unsupported target framework |
| `LARANET004` | Unsupported Laranet package version |
| `LARANET005` | Unsupported EF Core version |
| `LARANET006` | Duplicate top-level type declaration |
| `LARANET007` | Unbounded endpoint query heuristic |
| `LARANET008` | Direct `DbContext` use in a controller |
| `LARANET009` | DTO exposes an entity type |
| `LARANET010` | Missing or invalid connection string / invalid `appsettings.json` |
| `LARANET011` | Missing or short `Auth:Secret` |
| `LARANET012` | Missing `Seed:AdminPassword` while seeding is enabled |
| `LARANET013` | Missing `UserSecretsId` |
| `LARANET014` | Missing or mismatched pinned `dotnet-ef` manifest |
| `LARANET015` | SQLite directory does not exist |

Doctor does not claim to measure SOLID compliance, architectural quality, or
other properties that require human judgment.

## Commands

| Command | Generates |
| --- | --- |
| `laranet new <name>` | A new project |
| `laranet doctor` | Deterministic project diagnostics |
| `laranet route:list` | Routes declared in `Routes/Web.cs` and `Routes/Api.cs` |
| `laranet make:model <name>` | A model class in `Models/` |
| `laranet make:entity <name>` | A persisted entity, EF configuration and DbSet |
| `laranet make:migration <name>` | An EF migration under `Database/Migrations` |
| `laranet make:service <name>` | A service class in `Services/` (with `--interface`, its contract too) |
| `laranet make:controller <name>` | An ASP.NET Core controller in `Controllers/` (`--profile api` default, or `mvc`) |
| `laranet make:middleware <name>` | An ASP.NET Core middleware in `Middleware/` |
| `laranet make:all <name>` | A model, a service, and a controller together |
| `laranet make:resource <name>` | An API resource view model with `FromEntity` |
| `laranet make:crud <entity>` | An entity, DTOs, and CRUD endpoints |
| `laranet make:repository <name>` | An optional repository scaffold in `Repositories/` |
| `laranet make:page <path>` | A Razor page in `Pages/`, with a route derived from the path |
| `laranet make:view <path>` | A standalone Razor view in `Views/` |
| `laranet make:request <name>` | A request DTO and its FluentValidation validator |
| `laranet make:command <name>` | A command record, optionally with a handler |
| `laranet make:query <name>` | A query record, optionally with a handler; with `--list`, an HTTP list query object |
| `laranet make:handler <name>` | A handler for an existing command or query |
| `laranet install:permission` | Installs the optional Identity-based permission integration idempotently |
| `laranet make:dbcontext <name>` | A native EF Core context, isolated configurations, design-time factory, and additive DI registration |
| `laranet make:migration <name>` | Adds a migration through the pinned EF Core tool (`--context` for multiple contexts) |
| `laranet migrate` | Applies pending migrations through the pinned EF Core tool (`--context` for multiple contexts) |
| `laranet migrate:fresh` | Drops the database and reapplies every migration (`--context` for multiple contexts) |
| `laranet migrate:fresh --seed` | Recreates the database and seeds the administrator |
| `laranet make:config <name>` | Native options and dependency-injection registration |
| `laranet make:enum <name>` | A C# enum with `--values`, `--type` and `--flags` |
| `laranet make:mail <name>` | An editable `IMailable` class (`--fields`, `--view` for Razor HTML views) |
| `laranet make:component <name>` | A reusable Razor partial in `Views/Shared/Components/` |
| `laranet install:mail` | Installs optional `Laranet.Mail` with Mailpit defaults idempotently |
| `laranet install:multitenancy` | Installs optional multi-tenancy and an editable tenant catalog CRUD idempotently |
| `laranet make:admin-resource <name>` | Admin resource class with typed metadata |
| `laranet admin:install` | Installs the admin panel in the application |
| `laranet admin:resource <name>` | Generates an admin resource with auto-detection |
| `laranet admin:user` | Generates a seeder for the first admin user |
| `laranet admin:check` | Validates the admin installation |

Names are normalized to PascalCase. For example, `product-category`,
`product_category`, and `productCategory` all generate `ProductCategory`.

Suffixes are applied only when missing: `make:service Product` creates
`ProductService`, while `make:service ProductService` does not create
`ProductServiceService`.

## Examples

Generate a model inside an existing project:

```bash
cd src/MyApp
laranet make:model Product
```

This creates `src/MyApp/Models/Product.cs`:

```csharp
namespace MyApp.Models;

public class Product
{
    public int Id { get; set; }
}
```

Generate an API controller:

```bash
laranet make:controller Product
```

This creates `Controllers/ProductController.cs`:

```csharp
using Microsoft.AspNetCore.Mvc;

namespace MyApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductController : ControllerBase
{
    /// <summary>Lists resources.</summary>
    [HttpGet]
    public IActionResult Index() => Ok();

    /// <summary>Returns one resource by id.</summary>
    [HttpGet("{id}")]
    public IActionResult Show(string id) => Ok();

    /// <summary>Creates a resource.</summary>
    [HttpPost]
    public IActionResult Store() => Created();

    /// <summary>Updates a resource.</summary>
    [HttpPut("{id}")]
    public IActionResult Update(string id) => NoContent();

    /// <summary>Deletes a resource.</summary>
    [HttpDelete("{id}")]
    public IActionResult Destroy(string id) => NoContent();
}
```

The default `api` profile emits those five actions. The MVC profile emits the seven
view-oriented actions instead:

```bash
laranet make:controller Product --profile mvc
```

```csharp
public sealed class ProductController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Show(string id) => View();
    public IActionResult Create() => View();

    [HttpPost]
    public IActionResult Store() => RedirectToAction(nameof(Index));

    public IActionResult Edit(string id) => View();

    [HttpPost]
    public IActionResult Update(string id) => RedirectToAction(nameof(Index));

    [HttpPost]
    public IActionResult Destroy(string id) => RedirectToAction(nameof(Index));
}
```

Generate a complete resource:

```bash
laranet make:resource Product --output src/MyApp
```

```text
src/MyApp/
├── Models/Product.cs
├── Services/ProductService.cs
└── Controllers/ProductController.cs
```

Generate a middleware:

```bash
laranet make:middleware RequestLogging
```

This creates `Middleware/RequestLoggingMiddleware.cs` with a standard
`RequestDelegate` pipeline component. Register it with
`app.UseMiddleware<RequestLoggingMiddleware>()`.

The repository generator is optional and intentionally minimal. Laranet does
not assume a repository layer:

```bash
laranet make:repository Product
```

This creates an empty `Repositories/ProductRepository.cs` scaffold. Complete it
only when the abstraction solves a real problem in your application. It is never
included in `make:resource`.

`make:service` and `make:repository` accept `--interface` for projects that do
want the contract: it writes `I<Name>Service` / `I<Name>Repository` next to the
implementation and makes the class implement it.

```bash
laranet make:repository Product --interface
```

## Generate list queries

`make:query --list` generates the object a list endpoint binds from the query
string, which is a different artifact from the CQRS query record below:

```bash
laranet make:query Product --list --fields "IsActive:bool,MinPrice:decimal"
```

This creates `App/Http/Queries/ProductQuery.cs`. Inside a `laranet` project it
extends `Common/PagedQuery`, so only the entity-specific filters are declared:

```csharp
using MyApp.Common;

namespace MyApp.App.Http.Queries;

public class ProductQuery : PagedQuery
{
    /// <summary>Optional IsActive filter.</summary>
    public bool? IsActive { get; set; }
}
```

Every filter is nullable, because a filter that is absent must not narrow the
result. Outside a `laranet` project the class carries its own paging members so it
compiles standalone. `--list` cannot be combined with `--mediator`,
`--with-handler`, `--with-tests`, or a non-default `--profile`.

## Generate CQRS code

The CQRS commands generate ordinary, editable C# files. They are code generators,
not a CQRS runtime, and they do not add `Laranet.CQRS`, `ICommand<T>`, `IQuery<T>`,
or handler contracts to any Laranet package.

```bash
laranet make:command CreateOrder
laranet make:query FindOrder
laranet make:handler CreateOrderCommand
```

Names receive the appropriate suffix when it is missing. The default `none`
mediator emits a plain record and a simple handler with no external dependency.
Optional contracts can be generated for applications that already reference the
corresponding library:

```bash
laranet make:command CreateOrder --mediator mediatr --with-handler
laranet make:query FindOrder --mediator wolverine --with-handler
```

`mediatr` emits `IRequest<T>` and `IRequestHandler<,>` contracts. `wolverine`
emits Wolverine's `ICommand` and `IQuery<T>` contracts. The CLI does not install
or reference either mediator package; add the package to the generated application
when using those options.

### CQRS profiles and files

| Profile | Request files | Handler files |
| --- | --- | --- |
| `simple` (default) | `Commands/` or `Queries/` | `Handlers/` |
| `standard` | `Application/Commands/` or `Application/Queries/` | `Application/Handlers/` |
| `clean` | `Application/Features/Commands/` or `Queries/` | `Application/Features/Handlers/` |

Use `--with-handler` with `make:command` or `make:query` to generate both files.
Use `--with-tests` to generate an xUnit scaffold for the request. The test scaffold
expects the target project to reference xUnit; it is opt-in.

CQRS generators support `--output`, `--namespace`, `--profile`, `--mediator`,
`--with-tests`, `--force`, `--dry-run`, `--flat`, and `--interactive`.
`make:handler` infers whether the request is a command or query from the `Command`
or `Query` suffix.

## Install optional capabilities

`laranet install:permission [--output <dir>] [--dry-run] [--force] [--migration] [--endpoints]`
adds `Laranet.Permission`, patches the Identity `DbContext` (`IPermissionDbContext`,
three `DbSet`s, `ApplyLaranetPermissions()`), and generates `Config/PermissionConfig.cs`
and `docs/PERMISSION.md` in an existing .NET 10 Identity project, leaving it compiling.
It is idempotent, protects generated files through the manifest, never edits
`Program.cs`, and never applies migrations. `--migration` only scaffolds an
`AddPermissions` migration; `--endpoints` generates optional role/permission endpoints
and read-only Identity inspection (`/api/audit/identity`, tokens masked).

## Generate a DbContext

`make:dbcontext` generates native EF Core code. It does not introduce a
`LaranetDbContext` base class or a persistence abstraction:

```bash
laranet make:dbcontext Catalog \
  --provider sqlite \
  --entities "Product,Order"
```

The generated files are:

```text
DbContexts/CatalogContext.cs
Configurations/Catalog/ProductConfiguration.cs
Configurations/Catalog/OrderConfiguration.cs
Factories/CatalogContextFactory.cs
Config/CatalogDatabaseConfig.cs
```

The context has `DbSet<T>` properties and calls `ApplyConfigurationsFromAssembly`
scoped to its own configuration namespace, so multiple contexts in the same project
do not share configurations. The factory implements `IDesignTimeDbContextFactory<T>`
and resolves `ConnectionStrings:CatalogContext` (or `--connection <key>`) from
environment variables, `appsettings.json`, and user-secrets. `Config/CatalogDatabaseConfig.cs`
exposes `AddCatalogDatabaseConfiguration(...)` for one line in `Program.cs`; it applies
`AddLaranetAuditing()` and `AddLaranetSoftDelete()` when the project references
`Laranet.EntityFrameworkCore`. The command also adds the EF Core provider package to the
nearest `.csproj` if it is missing.

Options:

| Option | Description |
| --- | --- |
| `--provider` | `sqlserver` (default), `postgres`, `mysql`, `mariadb`, or `sqlite`. |
| `--entities` | Comma-separated entity type names used for `DbSet<T>` and configurations. |
| `--connection` | The `ConnectionStrings:<key>` name; defaults to the context name. |
| `--output`, `--namespace`, `--force`, `--dry-run`, `--flat`, `--interactive` | Common generation options. |

### Multiple databases

Repeat `make:dbcontext` with a different name, provider, and connection key to add as many
databases as you need. Then select a context for migrations with `--context`:

```bash
laranet make:dbcontext Audit --provider postgres --connection AuditDb --entities "EventLog"
laranet make:migration AddEventLog --context MyApp.Database.DbContexts.AuditContext
laranet migrate --context MyApp.Database.DbContexts.AuditContext
```

Migrations for a named context go to `Database/Migrations/<Context>` so each context keeps
its own history. `--seed` is only for the default `AppDbContext` and cannot be combined
with `--context`.

## Generate configuration

`make:config` generates a native options class and an extension method using
`Microsoft.Extensions.Options`:

```bash
laranet make:config Database --section Database --section Database:ReadOnly
```

This creates `Configuration/DatabaseOptions.cs` and
`Configuration/DatabaseServiceCollectionExtensions.cs`. The generated options
class has a `SectionName` constant and `init` properties. The registration uses
`AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()`. The
first section is the default options registration; additional sections are
registered as named options.

The generated configuration code is ordinary application code. It does not add
`LaranetOptions<T>` or a custom configuration system.

## Generate CRUD

`make:crud` generates an entity and a complete controller-based CRUD surface for it:

```bash
laranet make:crud Product --fields "Name:string,Price:decimal,Stock:int"
```

The generated code uses Entity Framework Core. The target project must reference
EF Core and contain a `DbContext`. The command discovers the only `DbContext` in
the nearest project, or accepts one explicitly:

```bash
laranet make:crud Product --context Shop.Data.ShopDbContext
```

`make:crud` does not modify your `DbContext`. Map the entity before using the
endpoints:

```csharp
public DbSet<Product> Products => Set<Product>();
```

All profiles generate controllers, so the host must register and map them:

```csharp
builder.Services.AddControllers();
// ...
app.MapControllers();
```

### Fields

Fields use `Name:type` pairs separated by commas. Types are case-insensitive, and
a `?` suffix makes a field nullable:

```bash
laranet make:crud Product \
  --fields "Name:string,Price:decimal,Description:string?,ReleasedOn:DateTime?"
```

Supported types: `string`, `int`, `long`, `decimal`, `double`, `float`, `bool`,
`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, and `Guid`. The default is
`Name:string`. `Id` is always generated as `int` and cannot be declared as a field.

### Profiles

Choose the amount of structure with `--profile`:

| Profile | Structure |
| --- | --- |
| `simple` (default) | Entity, request/response DTOs, and a controller that uses `DbContext` directly. |
| `standard` | Adds a service class and a dependency-injection registration extension. |
| `clean` | Adds domain, application, and infrastructure folders with a repository interface and implementation. |
| `modular` | Places the whole feature under `Features/<PluralEntity>/` with the `standard` structure. |

```bash
laranet make:crud Product --profile standard
laranet make:crud Product --profile clean
laranet make:crud Product --profile modular
```

The `clean` profile creates folders inside the current project. It does not create
separate projects. Move the folders into separate projects when your application
needs that boundary.

### Generated files

With the default `Product` entity:

| Profile | Files |
| --- | --- |
| `simple` | `Models/Product.cs`, `Contracts/ProductRequest.cs`, `Contracts/ProductResponse.cs`, `Controllers/ProductController.cs` |
| `standard` | The `simple` files plus `Services/ProductService.cs` and `Extensions/ProductServiceCollectionExtensions.cs` |
| `clean` | `Domain/Entities/Product.cs`, `Application/Products/ProductRequest.cs`, `Application/Products/ProductResponse.cs`, `Application/Abstractions/IProductRepository.cs`, `Infrastructure/Persistence/ProductRepository.cs`, `Application/Products/ProductService.cs`, `Controllers/ProductController.cs`, `Extensions/ProductServiceCollectionExtensions.cs` |
| `modular` | `Features/Products/Product.cs`, `Features/Products/ProductRequest.cs`, `Features/Products/ProductResponse.cs`, `Features/Products/ProductService.cs`, `Features/Products/ProductController.cs`, `Features/Products/ProductServiceCollectionExtensions.cs` |

The `standard`, `clean`, and `modular` profiles generate a registration extension.
Call it from the host:

```csharp
builder.Services.AddProductCrud();
```

The `simple` profile has no registration extension because the controller receives
the `DbContext` directly.

### CRUD options

| Option | Description |
| --- | --- |
| `-p`, `--profile <name>` | `simple` (default), `standard`, `clean`, or `modular`. |
| `-c`, `--context <type>` | Fully qualified `DbContext` type. Discovered by default. |
| `--fields <list>` | Comma-separated `Name:type` pairs. Defaults to `Name:string`. |

`make:crud` also supports `--output`, `--namespace`, `--force`, `--dry-run`,
`--flat`, and `--interactive`. With `--flat`, every file goes directly into the
output directory and uses the base namespace.

When an entity source already exists under `Models/` or `Entities/`, `make:crud`
introspects it instead of regenerating the model. Use `--from-model` to require
that behavior or `--scaffold` to explicitly create a new entity. Introspection
uses the real key type, inherited properties, nullable annotations, common data
annotations, `CompanyId`, `IAuditable`, and `ISoftDeletable`. `--force` only
controls overwriting generated output.

## Generation options

| Option | Description |
| --- | --- |
| `-o`, `--output <dir>` | Output directory. Defaults to the current directory. |
| `-n`, `--namespace <ns>` | Namespace for generated code. Inferred by default. |
| `-f`, `--force` | Overwrites existing files. |
| `--dry-run` | Shows the files that would be generated without writing them. |
| `--flat` | Places files directly in the output directory instead of convention folders. |
| `-i`, `--interactive` | Prompts for missing values and overwrite confirmation. |

## Namespace inference

When `--namespace` is omitted, the CLI walks up from the output directory to the
nearest `.csproj` file and uses:

1. `RootNamespace`, when present.
2. `AssemblyName`, when present.
3. The project file name.

Convention folders are appended to the base namespace:

| Command | Namespace |
| --- | --- |
| `make:model Product` | `<base>.Models` |
| `make:service Product` | `<base>.Services` |
| `make:controller Product` | `<base>.Controllers` |
| `make:middleware Product` | `<base>.Middleware` |
| `make:crud Product` | Profile-specific folders such as `<base>.Models` and `<base>.Contracts` |
| `make:repository Product` | `<base>.Repositories` |

With `--flat`, files use the base namespace directly.

If no project file can be found, pass `--namespace` explicitly.

## Customizing templates

The built-in templates can be overridden per repository. Create a
`.laranet/templates` directory in your project or repository root:

```text
.laranet/
└── templates/
    ├── model.tpl
    ├── service.tpl
    ├── controller.tpl
    ├── middleware.tpl
    └── repository.tpl
```

Templates are discovered by walking up from the output directory, so a single
directory at the repository root applies to every project inside it. When several
`.laranet/templates` directories exist, the nearest one wins.

Only the matching file is replaced. Folder, file name, and namespace remain
convention-based.

Templates support two placeholders:

| Placeholder | Replaced with |
| --- | --- |
| `{{Name}}` | The normalized type name, including its suffix |
| `{{Namespace}}` | The resolved namespace for the generated file |

Other `{{...}}` placeholders are left untouched.

For example, `.laranet/templates/model.tpl`:

```csharp
namespace {{Namespace}};

public sealed record {{Name}}(int Id, DateTime CreatedAt);
```

`laranet make:model Product` then generates `Models/Product.cs` with that
content. Empty template files are rejected with an error.

Project templates created by `laranet new` are built in and are not customized
through this mechanism yet.

## Explicit convention settings

Source introspection guesses conventions from the entity. When a name cannot be
inferred safely, declare it in `.laranet/crud.json`. The file is discovered the
same way templates are: the CLI walks up from the output directory to the nearest
`.laranet` folder.

```json
{
  "keyProperty": "BrandId",
  "serverManagedProperties": ["CreatedOn", "ModifiedOn"],
  "softDeleteProperty": "Deleted",
  "deletedAtProperty": "DeletedOn"
}
```

| Setting | Default | Effect |
| --- | --- | --- |
| `keyProperty` | `[Key]` or `Id` | Route constraint and DTO key; excluded from request DTOs. |
| `serverManagedProperties` | `CreatedAt`, `UpdatedAt` | Extra properties excluded from request DTOs. The built-ins are always excluded. |
| `softDeleteProperty` | `IsDeleted` | Property set to `true` by the generated delete action. |
| `deletedAtProperty` | `DeletedAt` | Timestamp property set by the generated delete action. |

Settings apply only when an existing entity is detected; scaffold mode generates
its own model. A configured soft-delete pair is validated against the entity, so
the generated code cannot reference a property that does not exist.

An unknown key, a malformed document, or a property the entity does not declare
stops generation with an actionable error instead of producing guessed code.

## Interactive mode

Add `--interactive` (`-i`) to `new` or any `make` command to be prompted for
missing values and overwrite confirmations:

```text
$ laranet new --interactive
Project name: shop-api
Template [laranet/minimal-api/mvc/layered/hexagonal/modular/console] (laranet): minimal-api
Layout [project/repository] (project): repository
Packages [core,data,efcore,aspnetcore,validation,http,admin,admin-aspnetcore,admin-efcore] (none): data,efcore
```

```text
$ laranet make:model --interactive
Name: Product
Namespace: Shop.Api
```

Behavior:

- Values provided on the command line are never asked again.
- Supplying any `--with` value skips the package question and uses exactly the
  requested packages.
- In `make` commands, the namespace is only requested when it cannot be inferred
  from a project file.
- `make:crud` prompts for the profile when `--profile` is omitted. It prompts for
  the `DbContext` only when it cannot be discovered.
- Invalid names, namespaces, profiles, fields, and context types are reported and
  re-prompted.
- Existing files prompt once for confirmation before anything is written.
- Without `--interactive`, commands never read from standard input.

## Overwrite protection

Existing files are never overwritten unless `--force` is specified. When a
command generates several files, all conflicts are reported before anything is
written, so a failed command does not leave a partial result.

Generation also writes `.laranet/manifest.json`, which records a SHA-256 for every
file it produced. On the next run each target is classified:

| State | Meaning | Without `--force` |
| --- | --- | --- |
| new | The file does not exist yet | Created |
| unchanged | Generated here and untouched since | Regenerated |
| modified | Generated here, then edited by hand | Refused |
| unknown | Exists but was not generated here | Refused |

Regeneration is therefore routine, while a file you edited yourself always needs an
explicit `--force`. A missing or corrupt manifest simply makes every existing file
`unknown`; it never blocks generation.

`laranet new` also refuses to write into a directory that already contains
files, unless `--force` is specified. Unrelated files in that directory are
never deleted.

Use `--dry-run` to inspect the planned files first:

```bash
laranet make:resource Product --dry-run
```

## Requirements

- .NET 10 SDK

## License

Laranet is licensed under the [MIT License](https://github.com/TheJavaZ/Laranet/blob/main/LICENSE).
