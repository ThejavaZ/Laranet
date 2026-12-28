# Changelog

All notable changes to Laranet will be documented in this file.

This project follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.4.15] - 2026-12-27

### Added

- `Laranet.MultiTenancy` and `Laranet.MultiTenancy.EntityFrameworkCore` (Phase 2 of
  [ADR-0025](docs/architecture/decisions/0025-optional-multitenancy-integration.md)):
  scoped `ITenantContext`, `ClaimTenantResolver` (Identity claim) by default, opt-in
  `X-Tenant` header resolver behind an allowlist, `TenantResolutionMiddleware` with
  configurable `RequireTenant` fail-closed semantics, `Tenant` catalog with
  `ITenantStore`/`ITenantService`, composable EF Core tenant query filters
  (`TenantId` with `CompanyId` alias) that preserve ADR-0009 soft-delete filters, and
  save-time tenant validation/stamping. Single-tenant projects are unaffected.
- `laranet install:multitenancy` installs both packages idempotently, patches the
  `DbContext`, `Program.cs`, middleware, and `appsettings.json`, and generates an
  editable tenant catalog CRUD (`/tenants` and `/api/tenant`) with
  `--identity-scope Shared|PerTenant`, `--require-tenant`, `--dry-run`, and `--force`.

### Fixed

- `install:admin` now always emits `using Laranet.Admin.EntityFrameworkCore;` in
  `Config/AdminConfig.cs` (required by `UseEfCore<TContext>()` even without
  `--standalone-auth`) and generates consistently indented registration lines.
- `EntityIntrospector` no longer misclassifies base types such as `IdentityUser` as
  interfaces, and recognizes the inherited `string Id` of Identity entities. As a
  result, `laranet admin:resource User` and `make:crud User` work on generated
  projects; `admin:resource` skips Identity-managed security columns.

## [0.4.14] - 2026-12-27

### Added

- Flagship Laranet UI design system with official branding and reusable Razor partials:
  buttons, fields, alerts, badges, tables, dialogs, overlays, skeletons, avatars,
  stats, pagination, empty states, and toasts.
- Cookie-based web authentication views for Login, Register, Forgot Password, Reset
  Password, Profile, Users, Roles, Permissions, External Logins, and Tokens. JWT API
  endpoints under `/api/Auth/*` remain unchanged.
- `laranet make:component <Name>`, `make:enum`, `make:mail` (with `--view`), and
  `install:mail` for Mailpit-ready SMTP (ADR-0024).
- `Laranet.Mail`: optional MailKit-based `IMailable`/`IMailer` integration with native
  Razor HTML rendering (`IMailViewRenderer`) and password-reset delivery.
- `install:permission --endpoints` now generates an editable CRUD stack in the
  application: API and web controllers, services, repository, resources, requests,
  validators, and Razor views for Users, Roles, and Permissions, plus user role
  assignment at `/users/{id}/roles` with `PermissionCache` invalidation. The
  package's `MapLaranetPermissionEndpoints()` stays published but is no longer generated.
- Shared `InstallerSupport` / `InstallerConfigPatchers` helpers unifying validation,
  package insertion, manifest-aware writing, and idempotent config patches across
  `install:*` commands; installers now resolve the manifest root from `laranet new`.

### Changed

- `_Navbar` was replaced by a collapsible `_Sidebar` (General, Administration,
  Security) and a minimal topbar with app name, Development badge, and avatar menu.
- The Welcome page is now a dashboard showing users, roles, permissions, and
  environment totals via `_Stat`, with safe placeholders before migrations or when
  permissions are not installed.
- Development-only branding: the topbar banner, footer note, and Welcome "Get started"
  card render only in `Development`; repeated "Read only"/"Editable" badges removed.
- Role permission assignment uses a matrix grouped by `resource.*` prefix with filter,
  select-all per group, and one save.
- Browser errors render the branded `Views/Home/Error.cshtml` page (with development
  details); API clients keep the `application/problem+json` contract.
- Replaced all `students.*` examples with `users.*` across templates, docs, and tests.

### Fixed

- The Identity cookie is now populated on every request (the default scheme is JWT),
  fixing the perceived sign-out when navigating to `/`.
- Users pagination links, cookie-authenticated logout antiforgery, and remember-me
  form binding.
- Razor header syntax `Name@sortIndicator(...)` printed literally; now explicit
  `Name @(sortIndicator(...))`.
- `.table-wrap` no longer becomes a two-axis scroll container that clipped table
  headers and rows when opening a `⋯` menu at any viewport width; cards hide thead
  deterministically, wrap long values, and stack the toolbar cleanly on mobile.

## [0.4.12] - 2026-12-26

### Added

- `laranet install:admin` configures the experimental Admin panel with idempotent packages, configuration, routes, and optional standalone authentication scaffolding.

- `laranet install:permission --endpoints` generates optional authenticated role and
  permission endpoints plus `GET /api/audit/identity`, a read-only inspection of
  Identity and permission tables with masked token values.
- `install:permission` now patches the Identity `DbContext` idempotently so the project
  compiles right after installation.

## [0.4.11] - 2026-12-25

### Added

- `laranet new` now opens an interactive project wizard by default on a real terminal,
  with `--no-interaction` for scripts/CI and `--interactive` to force it. The wizard
  shows templates, the five supported database providers, optional packages, Docker
  Compose, git initialization, a summary, and exact next steps.
- `--docker`, `--no-docker`, and `--git` project creation flags.
- Optional flagship Razor components: `Views/Shared/_Layout.cshtml`, `_Topbar.cshtml`,
  `_Navbar.cshtml`, and `_Footer.cshtml`, backed by plain CSS/JS and ready to delete or
  customize.

### Changed

- CLI command listings are now consistently in English and the terminal branding uses
  Lara's lantern with the official Laranet palette.
- NuGet package branding now uses `assets/branding/laranet-app-icon.png`.

### Framework features

- `Laranet.DependencyInjection`: opt-in convention-based registration with explicit
  registrations winning, scoped repositories/services, ambiguity detection, and safety
  exclusions.
- Optional `Laranet.AspNetCore` response envelopes: `ApiResponse<T>`,
  `LaranetResponse`, `LaranetResults`, paged `data`/`meta`, preserved pagination
  headers, and opt-in 422 validation mapping.
- `Laranet.Permission`: Identity-based permissions with `[Permission]`, role grants,
  direct user grants/denials, native Authorization policies, and cache invalidation.
- `laranet install:permission`: idempotent package/config generation with `--dry-run`,
  `--force`, and migration scaffolding that never applies migrations automatically.
- `make:dbcontext` and migration commands support multiple databases and contexts.

## [0.4.10] - 2026-12-25

This release removes the Tailwind CLI from generated projects in favour of plain
versioned CSS and JavaScript, and makes the CLI multi-database ready: any number of
`DbContext` types with isolated configurations, additive DI registration, and
per-context migrations.

### Added

- `wwwroot/js/app.js` as a default plain JavaScript entry point (no bundler or build
  step), loaded with `defer` by `Welcome.cshtml` in both `laranet` and `mvc`.
- Multi-database support: `make:dbcontext` now emits an additive
  `Config/<Context>DatabaseConfig.cs` registration (with `Laranet.EntityFrameworkCore`
  conventions when available), isolated `Configurations/<Context>/` configurations,
  a design-time factory that resolves `ConnectionStrings:<key>` from configuration,
  and adds the missing EF provider package to the `.csproj`.
- `--context` on `make:migration`, `migrate`, and `migrate:fresh` to work with any
  number of `DbContext` types, keeping named-context migrations under
  `Database/Migrations/<Context>`.

### Changed

- `make:dbcontext` places entity configurations under `Configurations/<Context>/` and
  scopes `ApplyConfigurationsFromAssembly` to that namespace, so multiple contexts in
  the same project stay isolated.
- `DbContextResolver` now also discovers `IdentityDbContext<T>` contexts, so `make:crud`
  reports ambiguity when a project has both the default and an additional context.

### Removed

- Tailwind CSS v4 from the `laranet` template: the pinned standalone CLI, its
  `scripts/tailwind.sh` and `scripts/tailwind.ps1` scripts, the `Styles/app.css` entry,
  the `LaranetTailwindCss` MSBuild target, the `~/.laranet/tools` cache, and the
  `LARANET_TAILWIND_DIR` / `LaranetTailwindSkip` knobs.

### Changed

- `wwwroot/css/app.css` is now versioned plain vanilla CSS with semantic selectors and
  no build step. `Welcome.cshtml` uses those semantic classes instead of utility classes.
- The `mvc` template now generates `wwwroot/css/app.css` and `wwwroot/favicon.svg` too,
  so its shared `Welcome.cshtml` is styled.
- Generated `.gitignore` no longer ignores `wwwroot/css/app.css` or `.laranet/tools/`.

## [0.4.9] - 2026-12-23

This release turns the `laranet` template into a self-sufficient web project: real
Tailwind CSS without Node.js, a native web root with private storage, and a Docker
Compose stack whose application is opt-in. It also finishes the generator surface
around it with controller profiles, optional interfaces, and HTTP list queries.

### Added

- The `laranet` template compiles Tailwind CSS v4 with the pinned standalone CLI
  (no Node.js/npm/Vite): `Styles/app.css`, `scripts/tailwind.sh` /
  `scripts/tailwind.ps1` with checksum-verified download and a user-level cache
  (`~/.laranet/tools`, override with `LARANET_TAILWIND_DIR`), and an incremental
  `LaranetTailwindCss` MSBuild target that runs before `BeforeBuild`.
- `wwwroot/` (native web root with `favicon.svg`) and `Storage/` for uploads and logs,
  outside the web root and ignored by git except for `.gitkeep`.
- `docker-compose.yml` for the `laranet` template: Mailpit (SMTP `1025`, UI `8025`) and
  the database service for server providers as default dependencies, Redis under the
  `cache` profile, and the application under the `full` profile. `docker compose up`
  never starts the application.
- `.env` (with generated development secrets) and `.env.example` as the single source of
  compose and container variables; `docker compose config` is valid for all five
  providers.
- A generated `AGENTS.md` describing the layout, commands, and conventions of the new
  project.
- `make:controller --profile api|mvc` emits the matching action conventions
  (`Index/Show/Store/Update/Destroy` for API, `Index/Show/Create/Store/Edit/Update/Destroy`
  for MVC).
- `make:service --interface` and `make:repository --interface` generate the
  `I<Name>Service` / `I<Name>Repository` contract next to the implementation and make it
  implement it.
- `make:query --list` generates the HTTP list query object a list endpoint binds with
  `[FromQuery]`: inside a `laranet` project it extends `Common/PagedQuery` and declares
  only the nullable filters passed with `--fields`; outside one, it carries its own
  paging members. The CQRS query record stays the default of `make:query`.

### Changed

- The `laranet` example user listing now uses Laranet for real: `Common/PagedQuery` is a
  `[FromQuery]`-bindable query object, the repository composes `Search`, an allowlisted
  `OrderBy`, and `PaginateAsync`, and the controller returns `PagedResult<T>` with the
  `Laranet.AspNetCore` pagination headers.
- `Config/UploadConfig` resolves `Storage/uploads` and `Storage/logs` through
  `ResolveUploadsPath` / `ResolveLogsPath` and documents serving uploads through an
  authorized endpoint instead of static-file middleware.

## [0.4.8] - 2026-12-22

This line publishes the work completed after the published `0.4.7` packages. NuGet
versions are immutable, so the `0.4.7` CLI on NuGet predates several of the features
below; `0.4.8` is the line that ships all of them together.

### Added

- `laranet new --database` selects `sqlite` (default), `sqlserver`, `postgres`,
  `mysql`, or `mariadb`. SQLite writes to `Database/<name>.db`; every provider ships its
  own EF package, migration, and connection string example.
- The `laranet` and `mvc` templates generate the same `Welcome.cshtml` at `/`, with
  `Routes/Web.cs` and `Routes/Api.cs` separating web and API registration.
- `Laranet.Web`, a Laravel-style `Route` facade over native ASP.NET Core endpoint
  routing, plus `laranet route:list` to inspect declarations without booting the app.
- `make:page`, `make:view`, `make:request`, `make:entity`, and `make:migration`.
  `make:entity` emits an entity, its EF configuration, and its DbSet in the application
  layout; `make:migration` adds migrations under `Database/Migrations`.
- `laranet migrate`, `laranet migrate:fresh`, and `laranet migrate:fresh --seed`.
  Generated projects expose `--laranet-seed` so seeding does not start the web server.
- `doctor` configuration diagnostics: connection string, JWT secret, seed password,
  user-secrets identifier, and pinned `dotnet-ef` version.
- Generators detect a `laranet` project and use its folders and namespaces; common
  generators have short aliases (`mm`, `ms`, `mc`, `mcr`, `mr`, `mrepo`), and a mistyped
  option like `-mcr` suggests the matching command.

### Changed

- The `laranet` template references every Laranet package from a catalog, so new
  packages are included automatically. `--with` accepts aliases or full identifiers.
- Project templates and element templates are data descriptors with embedded `.tpl`
  files; `verify-templates.sh` packs the packages under test and builds every template
  with warnings as errors.
- Documentation now describes Laranet as a toolkit by packages and a framework by
  template, with current package tables, installation, and migration status.
- Eleven production packages now include `Laranet.Web`.

### Fixed

- The soft-delete interceptor refuses a delete without `ApplySoftDeleteQueryFilters()`,
  and unique indexes on email and `UserNameIndex` are filtered per provider so a
  soft-deleted address can register again.
- The MariaDB template replaces the provider's migration history repository because its
  negative `GET_LOCK` timeout returns NULL on MariaDB.
- Migration commands reject a connection string that does not match the project's
  provider with an actionable error instead of a raw EF Core stack trace.
- `doctor` accepts the current Laranet package line instead of the old `0.2.x` range.

## [0.4.7] - 2026-12-19

### Added

- `laranet new` now defaults to the `laranet` template, a complete application
  architecture: `Config/` registration, ASP.NET Core Identity with JWT,
  `ErrorHandlingMiddleware`, EF Core with an initial migration, design-time factory,
  administrator seeder, OpenAPI/Scalar, rate limiting, CORS, Dockerfile, and CI
  workflow
  ([ADR-0018](docs/architecture/decisions/0018-generate-architecture-as-default-template.md)).
  `minimal-api` remains an explicit `--template` choice.
- Dynamic `--with` package selection through a catalog of all referenceable Laranet
  packages, accepting short names, comma-separated lists, repeated options, or full
  package identifiers.
- `Laranet.AspNetCore.Validation` supports MVC controllers through
  `AddLaranetValidation`, in addition to the Minimal API endpoint filter.
- The `laranet` template references every Laranet package so new packages are picked
  up from the catalog automatically.
- `laranet new --database` selects `sqlite` (default), `sqlserver`, `postgres`,
  `mysql`, or `mariadb`. SQLite writes its file to `Database/<name>.db` and needs no
  connection string; every provider ships its own EF Core package, migration, and
  connection string example.
- The `laranet` template filters the email and `UserNameIndex` unique indexes per
  provider so a soft-deleted address can register again; MySQL and MariaDB use
  nullable active-row columns maintained by a `SaveChangesInterceptor`.
- The `laranet` and `mvc` templates generate the same `Welcome.cshtml` at `/`, with
  application state and links to health and API documentation. Web and API routes are
  registered from `Routes/Web.cs` and `Routes/Api.cs`; `mvc` adds 404/500 views.
- `Laranet.Web` declares ASP.NET Core endpoints with a Laravel-style `Route` facade.
- `laranet route:list` prints the routes declared in `Routes/Web.cs` and
  `Routes/Api.cs`, with `--json` support, without building or starting the app.
- `make:page`, `make:view`, and `make:request` generate Razor pages/views and request
  DTOs with FluentValidation validators; the templates map Razor Pages so generated
  pages are routable from their path.
- `doctor` checks generated application configuration: connection string, JWT secret,
  seed password, user-secrets identifier, and pinned `dotnet-ef` version. It resolves
  values from `appsettings.json`, user-secrets, and environment variables, and now
  accepts the current Laranet package line.
- Generators detect a `laranet` project and write to its layout (`App/Models`,
  `App/Http/Controllers`, `Database/DbContexts`, ...) instead of the root folders.
- Common generators have short aliases (`mm`, `ms`, `mc`, `mcr`, `mr`, `mrepo`), and a
  mistyped option like `-mcr` suggests the matching command.
- `make:entity` generates a persisted object with its EF configuration and DbSet in the
  application layout, and `make:migration` adds a migration under
  `Database/Migrations` with the pinned EF Core tool.
- `laranet migrate`, `laranet migrate:fresh`, and `laranet migrate:fresh --seed` wrap
  the pinned EF Core tool. Generated projects expose `--laranet-seed` so seeding runs
  without starting the web server. The commands reject a connection string that does
  not match the project's provider with an actionable error.

### Changed

- Project templates are declared as descriptors; `ProjectPlanner` is resolved through
  the generator registry and project files emit explicit versions and
  `UserSecretsId` where needed.
- Element templates render through a single `TemplateRenderer`; the CRUD templates
  are embedded `.tpl` files under `src/Laranet.Cli/Templates/Crud`.
- Shared CLI command symbols, input resolution, and error handling live in
  `CommandSymbols`, `InputResolver`, and `CliGuard`; command suggestions come from the
  registered commands.
- `verify-templates.sh` packs the Laranet packages under test into a temporary feed and
  builds every template, including `laranet`, with warnings as errors.

### Fixed

- The soft-delete interceptor refuses a delete when `ApplySoftDeleteQueryFilters` is
  missing instead of leaving deleted rows visible.
- The `laranet` template filters both the email index and Identity's `UserNameIndex`
  with `[IsDeleted] = 0`, so a soft-deleted email can register again.
- The MariaDB template replaces the provider's migration history repository because
  its `GET_LOCK` call uses a negative timeout that MariaDB rejects.

## [0.4.6] - 2026-11-16

### Added

- Declarative admin registration: `AddLaranetAdmin(options => ...)` with
  `AddResource(...)`, `AddResourceFromModel<TModel>(...)`,
  `DiscoverResources(assembly)`, and `AddAdapter(...)`
  ([ADR-0014](docs/architecture/decisions/0014-reduce-registration-ceremony.md),
  [ADR-0015](docs/architecture/decisions/0015-field-inference-from-model-metadata.md)).
- Field inference from model properties and DataAnnotations (`[Key]`,
  `[Required]`, `[StringLength]`, `[Range]`, `[Display]`, `[Editable]`,
  `[ScaffoldColumn]`); `Configure()` now only declares overrides.
- `UseEfCore<TContext>()` registration sugar in `Laranet.Admin.EntityFrameworkCore`.
- Per-operation admin policies (`Resource.Operation`) are materialized from the
  registered base policy on demand by a custom `IAuthorizationPolicyProvider`
  ([ADR-0016](docs/architecture/decisions/0016-synthesized-operation-policies.md)).
- Documentation: ADR-0014–0016, the admin field-inference guide, `Admin_ROADMAP`,
  FAQ, and Code of Conduct.

### Fixed

- Admin resource discovery matched no supported resource shape and ignored
  `AdminResourceAttribute` metadata.
- Updating a non-last field in `AdminResourceBuilder` returned the builder for
  the last field, so chained configuration landed on the wrong property.
- Per-operation policy loops are no longer required: the authorization bridge
  and every policy consumer fall back to the resource's base policy.
- Documentation version references now consistently describe the `0.4.x` line.

### Changed

- The sample registers a typed resource with inferred fields instead of an
  explicit metadata literal.
- Field redeclarations merge instead of resetting: explicit arguments win.

## [0.4.4] - 2026-11-15

### Added

- `laranet admin:install` generates the admin installation guide.
- `laranet admin:resource <Entity>` generates an Admin resource with auto-detection
  from existing entities.
- `laranet admin:user` generates a seeder that reads credentials from configuration
  or environment variables.
- `laranet admin:check` validates the admin installation with text and JSON output.

## [0.4.0] - 2026-11-15

### Added

- Experimental typed Admin resource metadata builder for fields, forms, search,
  filters, ordering, formatting, actions, permissions, and key discovery. The core
  remains provider-neutral and is not part of the published release train.
- Experimental `Laranet.Admin.AspNetCore` Razor Pages integration with conventional
  list, search, filter, pagination, create, edit, and delete pages. It uses native
  authorization and antiforgery and remains outside the release train.
- Experimental `Laranet.Admin.EntityFrameworkCore` adapter with provider-translatable
  search, filters, ordering, pagination, CRUD, and soft-delete support.
- `Laranet.Admin` now validates resource metadata before registration and includes
  a typed resource builder with search, filter, ordering, form, formatting, action,
  and permission conventions.
- `Laranet.Admin.AspNetCore` now includes a polished Razor Pages UI with
  confirmation, loading states, toasts, sorting, dynamic filters, relationship
  selectors, and bulk actions.
- Provider compatibility tests cover the EF Core admin adapter.

## [0.4.2] - 2026-11-15

### Changed

- `make:resource` now generates an API Resource view model. The previous
  model/service/controller scaffold is available as `make:all`.
- `make:dbcontext` design-time factories no longer contain hardcoded connection
  strings; they read `ConnectionStrings__<ContextName>` from the environment.

### Added

- `make:resource` for API Resource view models with `FromEntity`.
- CLI command map documentation.
- Vanilla CLI list output, dry-run tree, and Levenshtein command suggestions.

## [0.3.1] - 2026-11-15

### Added

- `make:crud` now introspects existing entities and generates DTOs and CRUD
  controllers without recreating the model. It supports `--from-model` and
  `--scaffold`, detects inherited properties, key types, nullable values,
  `CompanyId`, data annotations, and soft-delete conventions.

## [0.3.0] - 2026-11-14

### Added

- `Laranet.AspNetCore.Validation`, an optional FluentValidation endpoint filter for
  Minimal APIs. It provides `WithFluentValidation<TRequest>()` and
  `FluentValidationEndpointFilter<TRequest>`, runs every registered validator with
  `HttpContext.RequestAborted`, groups errors by property, and returns the native
  `ValidationProblemDetails` response with status `400`.
- Unit and integration tests for valid requests, invalid requests, multiple validators,
  grouped errors, the missing-validator contract, and opt-in behavior.
- ADR-0011 documenting the optional FluentValidation integration, its package boundary,
  and its limits.
- Validation API reference and updated validation guide covering native-first
  guidance, MVC limitations, opting out, and optional assembly scanning with
  `FluentValidation.DependencyInjectionExtensions`.
- CI and release workflows now pack and verify seven production packages, including
  the FluentValidation dependency and the absence of dependencies on other Laranet
  packages.
- `Laranet.Cli` now generates commands, queries, and handlers through
  `make:command`, `make:query`, and `make:handler`. Generation supports plain C#
  output, optional MediatR or Wolverine contracts, `simple`/`standard`/`clean`
  profiles, optional handlers and xUnit scaffolds, and the existing safe writer
  options.
- `Laranet.Cli` now generates native EF Core contexts and configuration through
  `make:dbcontext` and `make:config`, including provider selection, entity
  configurations, design-time factories, options binding, validation on start,
  and repeatable named configuration sections.
- `laranet doctor` now reports deterministic project-reference, framework/version,
  duplicate-type, and opt-in source heuristic diagnostics with text or JSON output,
  strict warning handling, and documented exit codes.
- Experimental `Laranet.Admin` provider-neutral contracts and a Razor Pages prototype
  for Products using SQLite, EF Core, and ASP.NET Core Identity. The prototype is not
  included in the 0.3.0 release train and remains gated on real-application validation.
- Sprint 21 readiness review froze the published `0.2.1` surface, confirmed the .NET 10
  and EF Core 10 compatibility baseline, audited package boundaries and metadata, and
  selected another `0.x` release line before `1.0.0`.

## [0.2.1] - 2026-11-14

### Added

- `Laranet.Http`, an optional convenience layer over `HttpClient`: typed `GetAsync<T>`, `PostAsync`, `PutAsync`, `PatchAsync`, and `DeleteAsync`; `HttpResult` and `HttpResult<T>` with explicit error kinds; cancellation, per-request timeouts, request and content headers, configurable JSON options, opt-in `ThrowOnError`, and `AddLaranetHttp` registration as a typed client.
- Safe retries for `Laranet.Http` through `RetryOptions`: idempotent methods by default, opt-in `POST` and `PATCH`, transient status codes and network failures, `Retry-After`, exponential backoff with jitter, a maximum delay, and a fresh request message and content for every attempt.
- Structured `Laranet.Http` logging with method, URL, status, duration, attempt, and retry delay, without bodies or sensitive headers.
- `Laranet.Http` integration tests against a local test server, including retry and `Retry-After` paths.
- ADR-0010 documenting the HTTP convenience layer, its limits, and its native `HttpClient` escape hatch.
- Opt-in EF Core conventions in `Laranet.EntityFrameworkCore`: `IAuditable` timestamps and `ISoftDeletable` soft delete, registered with `AddLaranetAuditing` and `AddLaranetSoftDelete`, plus `ApplySoftDeleteQueryFilters` for a native global query filter.
- `TimeProvider` support for deterministic auditing and soft-delete timestamps.
- ADR-0009 documenting why Laranet keeps EF Core conventions optional and close to the framework.
- EF Core conventions guide covering auditing, soft delete, filter composition, limitations, and provider differences.
- SQL Server, PostgreSQL, MySQL, and MariaDB provider compatibility tests, selected with `LARANET_TEST_PROVIDER` and backed by unique test databases.
- CI service containers for SQL Server 2022, PostgreSQL 17, MySQL 8.4, and MariaDB 11.4, plus provider-specific test steps.
- Verified provider translation differences for `Search` and verified `DateTimeOffset` storage differences across providers.
- Version 6 candidate for an authentication and security baseline: ASP.NET Core Identity, JWT bearer, and optional BCrypt through `IPasswordHasher<TUser>`.
- Development standards guide covering naming, project structure, async and cancellation, validation, DTOs, dependency direction, abstractions, and generated code.
- CLI generator contract (`IGenerator`, `GenerationContext`, `GenerationOptions`) that plans files independently from the command-line layer.
- Project templates: `minimal-api` (default), `mvc`, `layered`, `hexagonal`, `modular`, and `console`, with `webapi`/`web-api` retained as `minimal-api` aliases.
- `layered` and `hexagonal` templates that generate separate domain, application, infrastructure, and web projects with real project references and a solution.
- Template verification script that generates and builds every template, wired into CI.
- `laranet make:crud <Entity>` with `simple` (default), `standard`, `clean`, and `modular` profiles.
- CRUD field definitions through `--fields "Name:string,Price:decimal"`, including nullable `?` types and DataAnnotations validation in request DTOs.
- `DbContext` discovery from the nearest project, with `--context` for explicit selection.
- CRUD profile verification script that builds every profile and a flat layout in scratch EF Core web projects with warnings treated as errors, wired into CI.

### Changed

- CI now runs the full SQLite suite and the provider compatibility suite for SQL Server, PostgreSQL, MySQL, and MariaDB.
- CI now packs and verifies `Laranet.Http` as the sixth production package.
- The provider compatibility suite covers auditing and soft delete, including `IgnoreQueryFilters()` and query-filter composition.
- Provider compatibility documentation now includes MySQL, MariaDB, and verified `DateTimeOffset` storage differences.
- Testing documentation explains how to run provider compatibility tests locally, including MySQL and MariaDB.
- `Laranet.EntityFrameworkCore` package metadata now describes the optional conventions and includes their tags.
- Feedback intake now uses a Question issue template instead of a GitHub Discussions link that was unavailable.
- CLI generators now compose through a registry and share conflict, `--force`, and `--dry-run` handling in one writer.
- `laranet new` now defaults to the `minimal-api` template; the interactive prompt lists every template.
- Multi-project templates always create a solution and place projects under `src/`; `--with-*` package flags apply to the web host.
- `make:crud` uses controllers for every profile so one host configuration (`AddControllers`/`MapControllers`) works across all profiles.
- Generated `DbContext` references use `global::` so they remain valid from namespaces that share a prefix with the context namespace.

### Security

- Pinned `System.Security.Cryptography.Pkcs` to 9.0.22 in the test project to replace the vulnerable 9.0.11 pulled by `Microsoft.Data.SqlClient` 6.1.7.

## [0.1.1] - 2026-11-12

### Added

- Multi-column `Search` overload that matches a term in any of several string properties using a single translated `OR` expression.
- ADR-0005 documenting the decision to keep the `Laranet` core package intentionally empty.
- Ecosystem architecture document defining package boundaries, dependency rules, architectural profiles, and the `0.1.0` → `1.0.0` roadmap.
- ADR-0006 positioning Laranet as a modular toolkit with framework-like tooling.
- ADR-0007 establishing the `simple` generation profile as the default.
- Version 3 roadmap covering standards, project templates, `make:crud`, EF Core conventions, validation, and `laranet doctor`.
- Version 4 roadmap covering the optional admin panel, web and Blazor templates, relationship and adapter research, and ecosystem hardening.
- ADR-0008 defining the runtime and tooling version train, the criteria for `1.0.0`, and the exception process for independent tooling lanes.
- Version 5 roadmap defining `1.0.0` as a stability contract: release integrity, Data Experience improvements, a bounded diagnostics catalog, an enterprise template, and migration documentation.
- Version 6 roadmap documenting post-`1.0` application capabilities as a direction: modules, API resources, events, jobs, permissions, and deferred multi-tenancy.
- Branding assets under `assets/branding` and a shared NuGet package icon for all production packages.
- Documentation for core concepts, dependency injection, extensibility, the public API reference, relationships, validation, error handling, contribution, development workflow, testing guidelines, and branding.
- CI validation that every production package includes the shared icon.

### Changed

- Added `PackageIcon` to the shared NuGet metadata so every production package displays the Laranet icon.
- The README and documentation index now use the Laranet logo and link to the new concepts, API reference, guides, development, and branding sections.

## [0.1.0] - 2026-11-08

### Added

- Initial repository structure and project documentation.
- Repository development conventions and configuration.
- `Laranet.Data` package with `IQueryable` search, sorting, conditional filtering, and pagination utilities.
- Package README for `Laranet.Data`.
- Typed `ThenBy` overload for `IOrderedQueryable<T>` that accepts a `SortDirection`.
- Dynamic `OrderBy` and `ThenBy` overloads that validate property names against an `IReadOnlyCollection<string>` allowlist.
- Provider compatibility documentation for `Laranet.Data`.
- `Laranet.EntityFrameworkCore` package with asynchronous pagination through `PaginateAsync()`.
- Cancellation token support for asynchronous pagination.
- `Laranet.AspNetCore` package with pagination HTTP headers and Minimal API results.
- `Laranet.Cli` .NET tool with `make:model`, `make:service`, `make:controller`, `make:middleware`, `make:resource`, and `make:repository` code generation commands. The repository generator is an optional, intentionally minimal scaffold and is not part of `make:resource`.
- `laranet new` command that creates `webapi` and `console` projects with namespace inference, optional solution-free structure, and optional `Laranet.Data`, `Laranet.EntityFrameworkCore`, and `Laranet.AspNetCore` package references.
- Namespace inference from the nearest project file and conventional output folders for generated code.
- User-defined templates that override the built-in code generators through a `.laranet/templates` directory, using `{{Name}}` and `{{Namespace}}` placeholders.
- Interactive mode (`--interactive`) for project creation and code generators, with prompts for missing names, templates, package references, namespaces, and overwrite confirmation.
- Configurable project layouts (`project` and `repository`) and optional solution generation with `--sln`.
- Runnable console and Web API samples under `samples/`, covering `Laranet.Data`, `Laranet.EntityFrameworkCore`, and `Laranet.AspNetCore`.
- Getting-started guides for installation, quick start, and a complete first application.
- Package overview and practical guides for data access, pagination, and the CLI.
- Migration and upgrade guidance for the initial `0.x` release period.
- ADR-0004 documenting the decision to generate ordinary, editable C#.
- Tag-driven release workflow that validates, packs, and publishes the five production packages to NuGet.org.
- `SECURITY.md` with the private vulnerability reporting process.
- Package README for the `Laranet` core package and CI validation of its NuGet metadata.

### Changed

- Aligned the `Laranet.Data` package version with the core package at `0.1.0`.
- Added NuGet metadata to `Laranet.Data`: description, authors, MIT license, repository, tags, and README.
- Expanded XML documentation for provider-dependent search, sorting, and pagination behavior.
- CI now packs and validates five production packages, including `.nuspec` dependencies, metadata, version consistency, module-specific framework restrictions (EF Core only in `Laranet.EntityFrameworkCore`, ASP.NET Core only in `Laranet.AspNetCore`), and .NET tool packaging for `Laranet.Cli`.
- Expanded the `Laranet.Data` README with sorting, allowlist, conditional filtering, composition, and provider guidance.
- Centralized the SQLite integration test infrastructure in shared test support types.
- Completed the contribution guide with development, testing, commit, pull request, documentation, and security workflows.
- Expanded the documentation index to link only to pages that exist.
- Added `PackageProjectUrl` and `PackageReleaseNotes` to all production packages and CI validation for both.
- Extracted shared NuGet package validation into `.github/scripts/verify-packages.sh`, used by both CI and the release workflow.
- The release workflow now publishes through NuGet Trusted Publishing (`NuGet/login@v1` with GitHub OIDC and a short-lived key) instead of a stored `NUGET_API_KEY` secret.

### Fixed

- Removed Entity Framework Core from the production dependency graph; it is now referenced only by the test project.
- `Search` now sends its term as a provider parameter instead of embedding it as a SQL literal.
- The pagination integration test now exercises `Paginate` and verifies its count and paged queries.
- Corrected the documented meaning of `PagedResult<T>.PageSize` to reflect the effective page size.
- `Paginate` now executes only the count query when the collection is empty or the requested page is out of range, while preserving pagination metadata.

---

## Versioning

Laranet follows Semantic Versioning:

`MAJOR.MINOR.PATCH`

- **MAJOR:** Incompatible public API changes.
- **MINOR:** New functionality introduced in a backward-compatible manner.
- **PATCH:** Backward-compatible bug fixes.

During initial development, the project may use `0.x` versions. Public APIs should be considered subject to change during the `0.x` series.

## Release History

- `0.1.0` (2026-11-08): first public release of the five production packages.
- `0.1.1` (2026-11-09): multi-column `Search`, shared package icon, and documentation updates.

- `0.2.1` (2026-11-14): Laranet.Http, EF Core conventions, project templates, and `make:crud`.

[Unreleased]: https://github.com/TheJavaZ/Laranet/compare/v0.4.15...HEAD
[0.4.15]: https://github.com/TheJavaZ/Laranet/releases/tag/v0.4.15
[0.4.14]: https://github.com/TheJavaZ/Laranet/releases/tag/v0.4.14
