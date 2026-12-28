# CLI

`Laranet.Cli` creates projects and generates editable C# code. The complete command
reference is the [CLI package README](../../src/Laranet.Cli/README.md). This guide
covers the workflow.

## Install

```bash
dotnet tool install --global Laranet.Cli
laranet --version
```

Or pin it to a repository:

```bash
dotnet new tool-manifest
dotnet tool install --local Laranet.Cli
```

## Create a project

```bash
laranet new my-api
```

On a real interactive terminal, `laranet new` opens a wizard by default. It also works
with a pre-filled name:

```bash
laranet new
laranet new my-api
```

The wizard presents the template, database provider, optional packages, Docker Compose,
and git initialization choices, then shows a summary before writing files. Press Enter
to accept a visible default. Use `--no-interaction` in scripts and CI; redirected
terminals automatically use that mode. Use `--interactive` to force the wizard when
testing it with a custom input stream.

```bash
laranet new my-api --no-interaction
laranet new my-api --template laranet --database postgres --no-docker --git
```

`--docker`/`--no-docker` control the flagship Compose files (Docker is enabled by
default), and `--git` initializes a repository after generation. The wizard uses the
five providers already supported by the CLI: SQLite, SQL Server, PostgreSQL, MySQL,
and MariaDB.

Choose a template and a layout:

```bash
laranet new my-api --layout repository
laranet new my-web --template mvc
laranet new my-service --template layered
laranet new my-tool --template console --layout project
```

| Template | Structure |
| --- | --- |
| `laranet` (default) | One Web SDK project with `Config/`, Identity + JWT, EF Core with an initial migration, error handling, plain vanilla CSS, `wwwroot/` + `Storage/`, Docker Compose, and stub domain classes marked `STUB — replace`. |
| `minimal-api` | One Web SDK project with endpoints in `Program.cs`. |
| `mvc` | One Web SDK project with controllers and Razor views. |
| `layered` | Domain, application, infrastructure, and web projects. |
| `hexagonal` | The same projects, with ports and adapters. |
| `modular` | One Web SDK project with feature folders. |
| `console` | One executable project without ASP.NET Core. |

The default `laranet` template stores secrets in user-secrets (`UserSecretsId` is
already set in the project file) and ships a pinned local `dotnet-ef` tool plus
`InitialCreate` under `Database/Migrations`. Its README lists the configuration,
migration, and run commands. Files marked `STUB — replace` are examples for your
domain. `laranet` and `mvc` both generate `Views/Home/Welcome.cshtml` as the page at
`/`; `Routes/Web.cs` holds the conventional web route and `Routes/Api.cs` maps the
attribute-routed API controllers. The `mvc` template also generates 404/500 views
and re-executes error status codes through them.

SQLite is the default database and writes its file to `Database/<name>.db`. Select
another provider with `--database`:

```bash
laranet new shop-api --database sqlserver
laranet new shop-api --database postgres
laranet new shop-api --database mysql
laranet new shop-api --database mariadb
```

The generated project references the matching EF Core provider, ships a migration
for that engine, and documents its connection string. SQLite needs no connection
string; the other providers expect one through user-secrets or
`ConnectionStrings__DefaultConnection`.

## Web assets, storage, and Docker

`wwwroot/` is the native web root (`/css/app.css`, `/js/app.js`, `/favicon.svg`).
`wwwroot/css/app.css` is versioned plain vanilla CSS and `wwwroot/js/app.js` is plain
JavaScript loaded with `defer` by `Welcome.cshtml`: edit both directly with no CSS build
step, no bundler, no Node.js, and no external CLI. Both `laranet` and `mvc` generate them.
`Storage/` holds uploads and logs outside the web root; it is ignored by git except for
`.gitkeep`, and uploads must be served through an endpoint that resolves
`UploadConfig.ResolveUploadsPath` rather than static-file middleware.

`docker-compose.yml` uses `.env` (copy `.env.example` first; `.env` is ignored by git and
ships generated development-only secrets) as the single source of variables:

```bash
docker compose up                         # default dependencies only (Mailpit, plus the DB for server providers)
docker compose --profile full up --build  # include the application on http://localhost:8080
docker compose --profile cache up -d      # optional Redis
```

Mailpit listens on SMTP `1025` and its UI on `8025`; every service declares a real
healthcheck, and the app waits for `service_healthy`. `DB_HOST=localhost` is for the app
running on the host, while the app container overrides it with the compose service name.
`AGENTS.md` is generated with the layout, commands, and conventions of the new project.

| Layout | Structure |
| --- | --- |
| `project` (default) | Project files directly inside `<name>/`. |
| `repository` | Project under `<name>/src/<name>/` plus solution, README, and `.gitignore` at the root. |

Add `--sln` to the `project` layout to create a solution. The `repository` layout
always creates one. `layered` and `hexagonal` always use the repository shape
because they need a solution to build their projects together.

Reference optional packages during creation:

```bash
laranet new shop-api --with data,efcore,aspnetcore
```

## Generate code

```bash
cd src/MyApp
laranet make:model Product
laranet make:service Product
laranet make:controller Product
laranet make:middleware RequestLogging
laranet make:all Product
laranet make:resource Product
laranet make:crud Product --fields "Name:string,Price:decimal"
laranet make:command CreateOrder --with-handler
laranet make:query FindOrder --mediator mediatr
```

Inside a `laranet` project, generators follow the generated layout (`App/Models`,
`App/Http/Controllers`, `Database/DbContexts`, ...). Common generators also have short
aliases: `mm`, `ms`, `mc`, `mcr` (`make:crud`), `mr` and `mrepo`. A mistyped option such
as `-mcr` suggests the matching command.

Two opt-in shapes keep the generated code predictable:

```bash
laranet make:controller Product --profile mvc   # default: --profile api
laranet make:service Product --interface       # IProductService + ProductService
laranet make:repository Product --interface    # IProductRepository + ProductRepository
```

`--profile api` emits `Index/Show/Store/Update/Destroy` on an `[ApiController]`;
`--profile mvc` emits `Index/Show/Create/Store/Edit/Update/Destroy` on a `Controller`.
`--interface` writes the contract next to the implementation (in `App/Services/Interfaces`
inside a `laranet` project) and makes the class implement it. Interfaces are opt-in
because a repository abstraction must stay justified by a real use case.

Persisted objects follow a three-step flow inside a `laranet` project:

```bash
laranet make:entity Product --fields "Title:string,Price:decimal"
laranet make:migration AddProduct
laranet migrate
```

`make:entity` writes the entity to `App/Models`, its `IEntityTypeConfiguration` to
`Database/Configurations`, and a partial `AppDbContext` DbSet to `Database/DbSets`.
`make:migration` uses the EF tool pinned by the project and keeps the native
`Database/Migrations` output directory.

Razor and request generation:

```bash
laranet make:page Products/Index
laranet make:view Shared/Empty
laranet make:request StoreProduct --fields "Name:string,Email:string,Price:decimal"
```

Pages are routed from their path (`/Products/Index`) because the templates map Razor
Pages in `Routes/Web.cs`. Requests generate a DTO plus a validator that runs through
`Laranet.AspNetCore.Validation` when the project uses MVC controllers.

| Command | Output |
| --- | --- |
| `make:model <name>` | `Models/<Name>.cs` |
| `make:service <name>` | `Services/<Name>Service.cs`; with `--interface`, also `Services/Interfaces/I<Name>Service.cs` |
| `make:controller <name>` | `Controllers/<Name>Controller.cs` with `--profile api` (default) or `--profile mvc` conventions |
| `make:middleware <name>` | `Middleware/<Name>Middleware.cs` |
| `make:all <name>` | Model, service, and controller |
| `make:resource <name>` | API resource view model with `FromEntity` |
| `make:crud <entity>` | Entity, DTOs, and CRUD endpoints |
| `make:repository <name>` | Optional `Repositories/<Name>Repository.cs` scaffold; with `--interface`, also its contract |
| `make:page <path>` | `Pages/<Path>.cshtml`, with a route derived from the path |
| `make:view <path>` | `Views/<Path>.cshtml` |
| `make:component <name>` | `Views/Shared/Components/_<Name>.cshtml` reusable partial |
| `make:request <name>` | `App/Http/Requests/<Name>Request.cs` and its FluentValidation validator |
| `make:command <name>` | `Commands/<Name>Command.cs`, optionally a handler |
| `make:query <name>` | `Queries/<Name>Query.cs`, optionally a handler; with `--list`, the HTTP `App/Http/Queries/<Name>Query.cs` |
| `make:handler <name>` | `Handlers/<Name>Handler.cs` for a command or query |
| `make:dbcontext <name>` | EF Core context, isolated configurations, design-time factory, and additive DI registration |
| `migrate` | Applies pending migrations with the pinned EF Core tool (`--context` for multiple contexts) |
| `migrate:fresh` | Drops the database and reapplies every migration (`--context` for multiple contexts) |
| `migrate:fresh --seed` | Recreates the database and seeds the administrator |
| `make:config <name>` | Options class and native registration extension |
| `make:enum <name>` | C# enum with `--values`, `--type` and `--flags` |
| `make:mail <name>` | Editable `IMailable` class (`--fields`); `--view` adds a Razor HTML view |
| `make:admin-resource <name>` | Admin resource class with typed metadata |
| `admin:install` | Installs the admin panel in the application |
| `admin:resource <name>` | Generates an admin resource with auto-detection |
| `admin:user` | Generates a seeder for the first admin user |
| `admin:check` | Validates the admin installation |
| `route:list` | Lists routes declared in `Routes/Web.cs` and `Routes/Api.cs` |

## Migrations

The migration commands wrap the EF Core tool pinned in the generated project:

```bash
laranet migrate
laranet migrate:fresh
laranet migrate:fresh --seed
```

`migrate` restores the project and the local tool before applying pending migrations.
`migrate:fresh` drops the database and reapplies every migration. With `--seed`, it then
runs the generated `AdminSeeder` through the app's `--laranet-seed` mode, so the web
server is not started. The connection string and seed password are resolved the same
way as at runtime: environment variables, user-secrets, then `appsettings.json`. If the
connection string does not match the provider configured in `DatabaseConfig.cs`, the
command stops with an actionable error instead of a raw EF Core stack trace.

### Multiple databases and contexts

A project can have as many databases and `DbContext` types as it needs. Add another one
with `make:dbcontext`, selecting its provider and connection string key:

```bash
laranet make:dbcontext Audit --provider postgres --connection AuditDb --entities "EventLog"
```

This generates `AuditContext`, its design-time factory, configurations under
`Configurations/Audit/` (scoped to that context's namespace so configurations do not
leak between contexts), and an additive `Config/AuditDatabaseConfig.cs` with
`AddAuditDatabaseConfiguration(...)`. Register that one line in `Program.cs`:

```csharp
builder.Services.AddAuditDatabaseConfiguration(builder.Configuration);
```

The command also adds the EF Core provider package to the nearest `.csproj` when it is
missing. When the project references `Laranet.EntityFrameworkCore`, the registration
applies `AddLaranetAuditing()` and `AddLaranetSoftDelete()` to the new context too.

Work with a specific context using `--context <fully-qualified-type>`:

```bash
laranet make:migration AddEventLog --context MyApp.Database.DbContexts.AuditContext
laranet migrate --context MyApp.Database.DbContexts.AuditContext
```

Migrations for a named context are placed under `Database/Migrations/<Context>` so each
context keeps an independent history. `--seed` only applies to the default `AppDbContext`
and cannot be combined with `--context`. `make:crud` also accepts `--context` when
several `DbContext` types exist.

## Install optional capabilities

`laranet install:permission` adds the optional Identity-based permission integration
([ADR-0022](../architecture/decisions/0022-identity-based-permission-model.md),
[ADR-0023](../architecture/decisions/0023-idempotent-cli-install-commands.md)) to an
existing .NET 10 project:

```bash
laranet install:permission [--output <dir>] [--dry-run] [--force] [--migration] [--endpoints]
```

The command is idempotent and leaves the project compiling:

- Adds `PackageReference Include="Laranet.Permission" Version="<CLI version>"` once.
- Patches the Identity `DbContext` with `IPermissionDbContext`, the three permission
  `DbSet` properties, and `modelBuilder.ApplyLaranetPermissions()` (targeted, idempotent
  insertions that preserve the rest of the file).
- Generates `Config/PermissionConfig.cs` and `docs/PERMISSION.md` through
  `GenerationWriter` and `.laranet/manifest.json`, protecting edited files unless
  `--force` is supplied.
- `--endpoints` generates the editable roles/permissions CRUD stack described below.
- `--migration` scaffolds an `AddPermissions` migration but **never applies** migrations.
- Requires a project targeting `net10.0` with ASP.NET Core Identity.

`docs/PERMISSION.md` lists the single `AddPermissionConfiguration()` line to add to
`Program.cs`.

`install:auth` and `install:pagination` are not implemented: Identity/JWT and pagination
are already part of the flagship template.

## Manage roles and permissions

`laranet install:permission --endpoints` generates the whole CRUD stack as editable
application code — no package endpoint mapping in the middle:

```bash
laranet install:permission --endpoints [--migration] [--dry-run] [--force]
```

- API (JWT): `/api/role`, `/api/permission`, plus role-permission assignment routes.
- Web (Identity cookie): full CRUD for `/users` (create with password, edit, delete,
  role assignment at `/users/{id}/roles` with permission-cache invalidation),
  `/roles` (create, rename, delete, assign permissions) and `/permissions` (create,
  edit, delete), with search, toolbar, `⋯` row menus, delete confirmation dialogs,
  and auto-dismissing toasts.
- The permission matrix on `/roles/{id}` groups permissions by their `resource.*`
  prefix with a filter, select-all per group, and a single save.
- Layers: controllers, `Services/RoleService` and `PermissionCatalogService`,
  `App/Http/Repository/PermissionRepository`, `Contracts/*Resource`,
  `Requests/Store*Request` + `Update*Request`, and FluentValidation validators.
- `Config/PermissionConfig.cs` registers the generated services and repository; add
  `builder.Services.AddPermissionConfiguration();` once in `Program.cs`.

Read-only Identity inspection stays at `/security/logins` and `/security/tokens`.

## Install mail with Mailpit defaults

`laranet install:mail` configures `Laranet.Mail` on an existing .NET 10 project:

```bash
laranet install:mail [--output <dir>] [--dry-run] [--force]
laranet make:mail Welcome --fields "Name:string,Link:string" --view
```

It adds the `Laranet.Mail` package once, generates `Config/MailConfig.cs` and
`docs/MAIL.md`, inserts the `Smtp` section in `appsettings.json` (Mailpit defaults:
`localhost:1025`), and sets `Smtp__Host: mailpit` on the `app` service in
`docker-compose.yml`. Existing user values are preserved and `--dry-run`/`--force` are
honoured. Add `builder.Services.AddMailConfiguration(builder.Configuration);` once in
`Program.cs` and inject `IMailer` to send `IMailable` messages. View sent messages at
`http://localhost:8025`.

## Install optional multi-tenancy

`laranet install:multitenancy` adds the optional multi-tenancy packages and an editable
tenant catalog CRUD to an existing .NET 10 project (ADR-0025):

```bash
laranet install:multitenancy [--output <dir>] [--dry-run] [--force]
laranet install:multitenancy --identity-scope PerTenant --require-tenant
```

It adds `Laranet.MultiTenancy` and `Laranet.MultiTenancy.EntityFrameworkCore` once,
patches the `DbContext` to implement `ITenantDbContext` with a composable
`TenantId` query filter, inserts `AddMultiTenancyConfiguration(...)` in `Program.cs`
and `TenantResolutionMiddleware` after authentication, writes `MultiTenancy` defaults
in `appsettings.json`, and generates `/tenants` (cookie auth), `/api/tenant` (JWT auth),
`Config/MultiTenancyConfig.cs`, and `docs/MULTITENANCY.md`. Existing user values and
edited files are preserved unless `--force` is passed.

Tenant resolution uses the Identity `TenantId` claim by default. `X-Tenant` is opt-in
behind an allowlist and never enabled by default. Single-tenant projects need no
installer and carry no multi-tenancy cost.

## Flagship UI and authentication

The `laranet` template includes a branded, plain-CSS UI foundation with reusable
partials in `Views/Shared/Components/`: buttons, fields, alerts, badges, tables,
dialogs, overlays, skeletons, avatars, stats, pagination, and empty states. Generate
another partial with:

```bash
laranet make:component ConfirmDialog
```

The template also includes cookie-based web routes for `/login`, `/register`,
`/forgot-password`, `/reset-password`, `/profile`, and `/users`. The API JWT contract
under `/api/Auth/*` remains available for API clients. Password reset uses Identity
tokens and logs the development link by default; `laranet install:mail` delivers it
through SMTP/Mailpit.

The template ships `/roles` and `/permissions` as read-only discovery screens and
`/security/logins` and `/security/tokens` as read-only audit screens (authentication
token values and external provider keys are always masked). Running
`laranet install:permission --endpoints` upgrades `/roles` and `/permissions` to full
editable CRUD screens; logins and tokens stay read-only for security, and their
mutation stays with the application developer.

## Install the experimental Admin panel

`laranet install:admin` configures the optional Admin integration without overwriting
`Program.cs`:

```bash
laranet install:admin [--output <dir>] [--dry-run] [--force]
laranet install:admin --standalone-auth
```

It adds the three Admin packages, generates `Config/AdminConfig.cs`,
`Routes/Admin.cs`, and `Admin/README.md`, and leaves the application with two explicit
lines to add:

```csharp
builder.Services.AddAdminConfiguration(builder.Configuration);
app.MapAdminRoutes();
```

`--standalone-auth` additionally generates the EF design-time factory and configures the
experimental Admin authentication store. It requires `ConnectionStrings:AdminAuth` and
its own migration. Admin remains experimental and is never part of the default template.

## Route list

List the routes declared in `Routes/Web.cs` and `Routes/Api.cs` without building or
starting the application:

```bash
laranet route:list
laranet route:list --path src/MyApp --json
```

The output includes the HTTP method, the full path (with group prefixes), the endpoint
name, and the source file. `--json` returns the same entries as an array. The reader
understands `Route.*` declarations, `Route.Group`, native `MapGet`-style calls,
`MapControllerRoute`, and `[Http...]` attributes; patterns assembled at runtime are not
reported.

## Doctor

Run deterministic diagnostics from the project or repository root:

```bash
laranet doctor
laranet doctor --path src/MyApp --json
```

The command checks project-reference cycles, missing project references,
unsupported `net10.0`/Laranet/EF Core versions, and duplicate top-level type
declarations that can indicate generated-file conflicts. For generated
applications it also checks the connection string, JWT secret, seed password,
user-secrets identifier, and pinned `dotnet-ef` tool, resolving values from
`appsettings.json`, user-secrets, and environment variables. Missing connection
strings or secrets are errors; a missing secrets ID or tool manifest is a warning.
It never edits the inspected project.

Source heuristics are opt-in:

```bash
laranet doctor \
  --check-pagination \
  --check-controller-dbcontext \
  --check-dto-entities \
  --strict
```

These checks report warnings for likely unbounded endpoint queries, direct
`DbContext` use in controllers, and DTO properties exposing model entities.
Warnings return exit code `0` unless `--strict` is used. Errors return `1`;
invalid paths or unreadable project files return `2`.

`--json` returns a stable report with `diagnostics`, `errorCount`,
`warningCount`, and `exitCode`. The CLI does not claim to measure SOLID
compliance or overall architectural quality.

Names are normalized to PascalCase and suffixes are applied only when missing.

## Generate CQRS code

CQRS generation is CLI-only. It produces ordinary C# and does not add a
`Laranet.CQRS` package or runtime contracts. The default command and query output
has no external dependencies:

```bash
laranet make:command CreateOrder --with-handler
laranet make:query FindOrder
laranet make:handler CreateOrderCommand
```

Use `--mediator mediatr` to generate `IRequest<T>` and `IRequestHandler<,>`, or
`--mediator wolverine` to generate Wolverine's `ICommand` and `IQuery<T>` contracts.
The CLI does not install those packages; add them to the generated project yourself.

| Profile | Requests | Handlers |
| --- | --- | --- |
| `simple` (default) | `Commands/` or `Queries/` | `Handlers/` |
| `standard` | `Application/Commands/` or `Application/Queries/` | `Application/Handlers/` |
| `clean` | `Application/Features/Commands/` or `Queries/` | `Application/Features/Handlers/` |

`--with-handler` is available on `make:command` and `make:query`. `--with-tests`
adds an xUnit request scaffold. `make:handler` requires a name ending in
`Command`, `Query`, `CommandHandler`, or `QueryHandler`.

## Generate list queries

`make:query --list` is a different artifact from the CQRS query above: it generates
the object a list endpoint binds from the query string.

```bash
laranet make:query Product --list
laranet make:query Product --list --fields "IsActive:bool,MinPrice:decimal"
```

This writes `App/Http/Queries/ProductQuery.cs`. Inside a `laranet` project the class
extends the generated `Common/PagedQuery`, so `page`, `pageSize`, `search`, `sortBy`,
and `sortDescending` come from one place and only the entity-specific filters are
declared:

```csharp
using MyApp.Common;

namespace MyApp.App.Http.Queries;

public class ProductQuery : PagedQuery
{
    /// <summary>Optional IsActive filter.</summary>
    public bool? IsActive { get; set; }
}
```

Bind it with `[FromQuery] ProductQuery query` and compose the repository query with
`Search`, an allowlisted `OrderBy`, and `PaginateAsync`. Outside a `laranet` project
the generated class carries its own paging members so it compiles standalone; replace
them with your shared `PagedQuery` when you have one.

Every `--fields` filter is nullable, because a filter that is absent must not narrow
the result. `--list` cannot be combined with `--mediator`, `--with-handler`,
`--with-tests`, or a non-default `--profile`: those belong to the CQRS generator.

## Generate a DbContext

Generate a native EF Core context with configurations and a design-time factory:

```bash
laranet make:dbcontext Catalog \
  --provider sqlite \
  --entities "Product,Order"
```

This creates:

```text
DbContexts/CatalogContext.cs
Configurations/Catalog/ProductConfiguration.cs
Configurations/Catalog/OrderConfiguration.cs
Factories/CatalogContextFactory.cs
Config/CatalogDatabaseConfig.cs
```

The context uses `DbSet<T>` and `ApplyConfigurationsFromAssembly` scoped to its own
configuration namespace. The factory uses the selected provider (`sqlserver`,
`postgres`, `mysql`, `mariadb`, or `sqlite`; `sqlserver` is the default) and resolves
`ConnectionStrings:<ContextName>` (or `--connection <key>`) from environment variables,
`appsettings.json`, and user-secrets. The additive registration method is called once
from `Program.cs`. If the nearest `.csproj` does not reference the provider package, the
command adds it.

`--entities` is a comma-separated list. `--output`, `--namespace`, `--force`,
`--dry-run`, `--flat`, and `--interactive` work as with other generators.

## Generate configuration

Generate native options and registration:

```bash
laranet make:config Database \
  --section Database \
  --section Database:ReadOnly
```

The command creates `Configuration/DatabaseOptions.cs` and
`Configuration/DatabaseServiceCollectionExtensions.cs`. The options type has a
`SectionName` constant and `init` properties. Registration uses
`AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()`. The
first section is the default registration and additional sections are named
options registrations.

This is ordinary `Microsoft.Extensions.Options` code. The generator does not
create `LaranetDbContext`, `LaranetOptions<T>`, or a custom configuration system.

## Generate CRUD

`make:crud` creates an entity and a controller-based CRUD surface. The target
project must reference Entity Framework Core and contain a `DbContext`. The CLI
discovers the only context in the nearest project, or accepts one with
`--context`:

```bash
laranet make:crud Product --context Shop.Data.ShopDbContext
```

Fields are `Name:type` pairs. The `?` suffix makes a field nullable, and the
default is `Name:string`:

```bash
laranet make:crud Product \
  --fields "Name:string,Price:decimal,Description:string?,ReleasedOn:DateTime?"
```

Supported types: `string`, `int`, `long`, `decimal`, `double`, `float`, `bool`,
`DateTime`, `DateTimeOffset`, `DateOnly`, `TimeOnly`, and `Guid`. `Id` is generated
automatically.

Choose a profile with `--profile`:

| Profile | Structure |
| --- | --- |
| `simple` (default) | Entity, DTOs, and a controller that uses `DbContext` directly. |
| `standard` | Adds a service and a registration extension. |
| `clean` | Adds domain, application, and infrastructure folders with a repository interface and implementation. |
| `modular` | Places the feature under `Features/<PluralEntity>/` with the `standard` structure. |

The `clean` profile creates folders inside the current project; it does not create
separate projects. The `standard`, `clean`, and `modular` profiles generate an
`Add<Entity>Crud()` extension that you call from the host.

`make:crud` does not modify the `DbContext`. Map the entity yourself:

```csharp
public DbSet<Product> Products => Set<Product>();
```

All profiles generate controllers, so register them with `AddControllers()` and
`MapControllers()`. See the
[CLI package README](../../src/Laranet.Cli/README.md#generate-crud) for the full
file list of each profile.

### Existing entities

When `Models/<Name>.cs` or `Entities/<Name>.cs` already exists, `make:crud` reads
the source entity and generates the CRUD surface from it. The entity itself is
never regenerated in this mode:

```bash
laranet make:crud Brand
```

The introspector reads inherited properties, key types, nullable types, common data
annotations, `CompanyId`, `IAuditable`, and `ISoftDeletable`. A soft-deletable
entity receives a soft-delete operation instead of `DbSet.Remove`.

Use explicit modes when needed:

| Option | Behavior |
| --- | --- |
| `--from-model` | Requires an existing entity and fails if it cannot be analyzed. |
| `--scaffold` | Ignores an existing entity and requests a new model scaffold. |
| `--force` | Only controls overwriting output files; it does not select a mode. |

If the entity cannot be analyzed safely, the command fails instead of guessing its
key or properties. Existing generated files still use the normal conflict and
`--force` protections.

## Namespaces

Without `--namespace`, the CLI walks up to the nearest `.csproj` and uses
`RootNamespace`, `AssemblyName`, or the project file name. Convention folders are
appended to that base namespace.

Pass `--namespace` when no project file exists:

```bash
laranet make:model Product --namespace Shop.Api
```

## Custom templates

Override built-in generators through `.laranet/templates`:

```text
.laranet/
└── templates/
    ├── model.tpl
    ├── service.tpl
    ├── controller.tpl
    ├── middleware.tpl
    ├── repository.tpl
    ├── command.tpl
    ├── query.tpl
    └── handler.tpl
```

Templates support `{{Name}}` and `{{Namespace}}`. The nearest `.laranet/templates`
directory wins. CQRS templates also support `{{Request}}`, `{{Handler}}`, and
`{{Mediator}}`. Folder, file name, and namespace remain convention-based.

The built-in CRUD templates are ordinary `.tpl` files in
`src/Laranet.Cli/Templates/Crud/` and are embedded into the tool assembly at build
time. They are not part of the override catalog yet; edit them there and rebuild the
CLI to change the generated CRUD shape.

Example `.laranet/templates/model.tpl`:

```csharp
namespace {{Namespace}};

public sealed record {{Name}}(int Id, DateTimeOffset CreatedAt);
```

## Safe generation

- Existing files are never overwritten without `--force`.
- Conflicts are reported before writing, so a failed command does not leave a
  partial result.
- `--dry-run` shows the planned files.
- `--flat` places files directly in the output directory.
- `--interactive` (`-i`) prompts for missing values and overwrite confirmation.
- Without `--interactive`, commands never read from standard input.

## What the generator does not do

- It does not add runtime metadata or special attributes.
- It does not require a repository layer.
- `make:crud` does not modify your `DbContext` or `Program.cs`; map the entity and
  register controllers yourself.
- It does not modify existing application code.
- It does not replace `dotnet new` for general project scaffolding.

The generated code is normal C# that you own and can edit.

## Next steps

- [CLI package README](../../src/Laranet.Cli/README.md)
- [First application](../getting-started/first-application.md)
