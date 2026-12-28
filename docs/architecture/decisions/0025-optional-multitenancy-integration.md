# ADR-0025: Optional Multi-Tenancy Integration (`Laranet.MultiTenancy`)

- **Status:** Accepted
- **Date:** 2026-12-27
- **Related:** [ADR-0002](0002-optional-integrations.md),
  [ADR-0005](0005-intentionally-empty-core.md),
  [ADR-0006](0006-toolkit-with-framework-tooling.md),
  [ADR-0009](0009-optional-ef-core-conventions.md),
  [ADR-0022](0022-identity-based-permission-model.md),
  [ADR-0023](0023-idempotent-cli-install-commands.md),
  [ADR-0024](0024-optional-mail-integration.md),
  [Ecosystem](../../architecture/ecosystem.md)

## Context and Problem Statement

Applications built with Laranet increasingly need tenant isolation. Today each
application must hand-roll tenant resolution, a tenant column on every scoped entity,
query filters, and write-time validation. The CLI already recognizes `CompanyId` in
`EntityIntrospector` and CRUD conventions, but that is only a field convention: there
is no runtime tenant context, no enforcement, and no protection against cross-tenant
reads or writes.

[ADR-0009](0009-optional-ef-core-conventions.md) explicitly declares multi-tenancy and
tenant filters **out of scope** for `Laranet.EntityFrameworkCore`. Adding them there
would couple provider-neutral EF Core utilities to HTTP and Identity, violating the
minimal-dependency rule. The same reasoning that produced `Laranet.Permission`,
`Laranet.Admin`, and `Laranet.Mail` (ADR-0022, ADR-0012, ADR-0024) applies here: an
optional package plus an idempotent CLI installer, with generated code the developer
owns and can edit.

## Decision Drivers

- Keep `Laranet` Core empty (ADR-0005) and every integration optional (ADR-0002,
  ADR-0006).
- Stay idiomatic to .NET: native DI, `HttpContext`, EF Core query filters, and
  `IQueryable<T>` composition. No static `Tenant.Current()` facade or service locator
  (same boundary as ADR-0024).
- Preserve provider-neutral `IQueryable` composition: no premature materialization,
  no client-side evaluation, no provider-specific APIs outside the EF Core adapter.
- Fail closed on tenant-scoped operations when no tenant can be resolved; never fall
  back to reading all tenants by accident.
- Compose with [ADR-0009](0009-optional-ef-core-conventions.md)'s soft-delete query
  filters and `IgnoreQueryFilters()` semantics without silently replacing either.
- No `Result<T>`, no custom exception hierarchy. Standard .NET exceptions
  (`InvalidOperationException`, `UnauthorizedAccessException`) with actionable messages.
- Generated application code remains ordinary, editable C# (ADR-0004) installed
  through the shared `InstallerSupport` infrastructure (ADR-0023).
- Do not put tenant identity in a global ambient static; use a scoped `ITenantContext`
  resolved per request via `ITenantResolver`.

## Considered Options

1. **Optional `Laranet.MultiTenancy` package + optional EF Core adapter + CLI
   `install:multitenancy`.** Tenant resolution and contracts live in the provider-neutral
   package; query-filter composition and save-time validation live in the EF Core
   adapter; the installer leaves editable wiring in the application.
2. **Per-application tenant column and query filters (no new package).** Avoids a new
   package, but duplicates resolution, filter composition, and write validation in
   every app — the exact wheel-reinvention this toolkit exists to avoid.
3. **Add tenant filters to `Laranet.EntityFrameworkCore`.** Rejected: ADR-0009 keeps
   multi-tenancy out of that package, and it would introduce HTTP/Identity concerns
   into a provider-neutral data library.
4. **Automatic query filter over every entity with a `TenantId` column, with no opt-in
   marker.** Rejected: silent scoping can break shared catalogs (permissions, roles,
   lookup tables) and hides behavior from the developer ("no magic").
5. **Database-per-tenant or schema-per-tenant routing.** Out of scope for this
   decision: it requires connection-string/tenant provisioning infrastructure and a
   different migration strategy. Can be a separate ADR later.

## Decision Outcome

Chosen option: **option 1 — two optional packages plus an idempotent CLI
installer**, following the established pattern of ADR-0022/0023/0024.

### Package `Laranet.MultiTenancy` (provider-neutral)

- Target `net10.0`; depends only on the ASP.NET Core shared framework
  (`Microsoft.AspNetCore.Http.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions`).
  No dependency on `Laranet`, `Laranet.Data`, EF Core, or Identity EF Core.
- Public API (all with XML documentation):
  - `ITenantContext` (scoped): `string? TenantId`, `bool IsResolved`.
  - `ITenantResolver`: `Task<string?> ResolveAsync(HttpContext context, CancellationToken cancellationToken = default)`.
  - `ClaimTenantResolver` (default): reads a configurable claim (default `TenantId`)
    from `HttpContext.User` — aligned with ADR-0022 (Identity is the source of truth).
  - `MultiTenancyOptions`: `TenantClaimType`, `TenantPropertyName` (default
    `TenantId`, with `CompanyId` accepted as a compatibility alias for existing apps),
    `RequireTenant`, `ResolvedTenantHeader` (optional diagnostic header, never a
    trust source).
  - `AddLaranetMultiTenancy(this IServiceCollection, IConfiguration?, Action<MultiTenancyOptions>?)`
    with add-if-absent semantics (`TryAdd*`) and options binding from the
    `MultiTenancy` section.
  - `TenantResolutionMiddleware` (or an app-generated equivalent): resolves once per
    request into `ITenantContext` and fails closed when `RequireTenant` is enabled and
    no tenant is available.
- Host/header-based resolution, when explicitly needed for custom domains, is an
  **opt-in separate resolver** behind an allowlist; never enabled by default (prevents
  tenant spoofing via untrusted headers).

### Package `Laranet.MultiTenancy.EntityFrameworkCore` (optional adapter)

- Depends on `Laranet.MultiTenancy` and EF Core; no dependency on ASP.NET Core MVC.
- `ITenantDbContext` contract implemented explicitly by the application's
  `DbContext`, mirroring `IPermissionDbContext` (ADR-0022): the developer decides
  which `DbSet`s are tenant-scoped.
- `ITenantScoped` marker or `TenantId`/`CompanyId` property convention, applied via
  `modelBuilder.ApplyLaranetMultiTenancy()`. The adapter:
  - composes the tenant query filter with existing soft-delete filters from
    ADR-0009 so neither replaces the other;
  - validates on `SaveChanges`/`SaveChangesAsync` that a tenant-scoped entity's
    `TenantId` matches `ITenantContext.TenantId`, and optionally stamps new entities
    from the context (explicit option, no hidden magic);
  - throws `InvalidOperationException` with an actionable message on mismatch or
    unresolved tenant. Standard EF Core exceptions propagate unchanged.
- All provider compatibility rules of ADR-0009 apply; SQLite, SQL Server,
  PostgreSQL, MySQL, and MariaDB are covered by integration tests.

### CLI `install:multitenancy`

Idempotent, built on `InstallerSupport` and `InstallerConfigPatchers` (ADR-0023):

1. Adds `PackageReference` for `Laranet.MultiTenancy` and
   `Laranet.MultiTenancy.EntityFrameworkCore` once.
2. Patches the target `DbContext` to implement `ITenantDbContext` and call
   `modelBuilder.ApplyLaranetMultiTenancy()` (targeted, idempotent insertions that
   preserve the rest of the file).
3. Adds `builder.Services.AddMultiTenancyConfiguration(...)` in `Program.cs` and
   `app.UseMiddleware<TenantResolutionMiddleware>()` after authentication (the
   middleware itself ships in `Laranet.MultiTenancy`), and generates
   `Config/MultiTenancyConfig.cs` and `docs/MULTITENANCY.md`.
4. Inserts `MultiTenancy` defaults in `appsettings.json` only when absent, preserving
   user values.
5. Generates an editable **tenant catalog CRUD** following the
   [ADR-0023](0023-idempotent-cli-install-commands.md) installer pattern: web and API
   controllers, service, repository, resource, `StoreTenantRequest` /
   `UpdateTenantRequest`, FluentValidation validators, and Razor views under
   `Views/Tenants/`. The `Tenant` entity (`Id`, `Name`, `Slug`, `IsActive`) and
   `ITenantService` / `ITenantStore` live in `Laranet.MultiTenancy`, so every app gets
   the same contract while keeping all generated wiring editable.
6. Honours `--dry-run`, `--force`, and `.laranet/manifest.json`; never applies
   migrations, never starts containers, never sends mail.

### Not part of this decision

- Changing `Laranet` Core or `Laranet.EntityFrameworkCore` (ADR-0005, ADR-0009).
- Introducing `Result<T>` or a custom exception hierarchy.
- Database-per-tenant / schema-per-tenant connection routing.
- Automatically scoping Identity's `AspNetRoles`, `AspNetUserRoles`, or permission
  tables: whether those are shared or per-tenant is an explicit application decision
  documented in `docs/MULTITENANCY.md`.
- Adding a `Laranet.MultiTenancy` package before this ADR is **Accepted**.

## Consequences

### Positive

- Reusable, fail-closed tenant isolation across Laranet applications without
  hand-rolling query filters and write checks in every project.
- Native DI and `IQueryable` composition; no static ambient tenant; provider-neutral
  core with EF Core concerns isolated in an optional adapter.
- Composes with ADR-0009 soft delete, ADR-0022 permissions, and the experimental Admin
  integration; generated wiring stays editable C# (ADR-0004).
- CLI `CompanyId` recognition already present in `EntityIntrospector` gains a clear
  runtime counterpart with a documented migration alias.

### Negative

- Two more optional packages to version, pack, document, and validate, plus a
  middleware in the request pipeline.
- Query-filter composition with soft delete is subtle in EF Core and must be tested
  across all five supported providers; `IgnoreQueryFilters()` bypasses tenant scoping
  by design and must be documented as a privileged operation.
- Existing applications adopting multi-tenancy must backfill `TenantId` and choose
  whether Identity/permission tables are shared or per-tenant.
- Trust boundary: accepting host/header resolvers without an allowlist would allow
  tenant spoofing, so defaults must stay claim-based.

## Resolved Decisions (2026-12-27)

1. **Canonical tenant key:** `TenantId`, with `CompanyId` accepted as a compatibility
   alias for existing applications that already use the CLI's CRUD convention.
2. **Tenant resolution:** `ClaimTenantResolver` (Identity `TenantId` claim) is the
   default. An opt-in `HeaderTenantResolver` reading **`X-Tenant`** is available behind
   an explicit allowlist of trusted tenants/origins and is never enabled by default.
   `RequireTenant` is configurable; when enabled and no tenant is resolved, the request
   fails closed (`401`/`403`). A separate explicit public-tenant resolver may be wired
   for anonymous routes, documented in `docs/MULTITENANCY.md`.
3. **Shared vs per-tenant Identity/permissions:** both modes are supported and chosen
   per installation (`MultiTenancy:IdentityScope = Shared | PerTenant`). Identity users,
   roles, and `Laranet.Permission` tables can be global (shared) or tenant-scoped; the
   installer generates editable code and documentation for the chosen mode. There is no
   hidden global scope imposed by the package.
4. **Single-tenant projects remain first-class:** a project without `install:multitenancy`
   has zero multi-tenancy middleware, packages, or runtime cost. Multi-tenancy is
   strictly opt-in; not every Laranet application is multi-tenant.
5. **Tenant catalog CRUD:** the tenant catalog is manageable as an editable CRUD stack,
   not just as a raw database row (see below).

## Implementation Phases

1. **Phase 1 (IMPLEMENTED):** ADR acceptance and resolution of the design decisions.
2. **Phase 2 (IMPLEMENTED):** `Laranet.MultiTenancy` and `Laranet.MultiTenancy.EntityFrameworkCore`
   packages, unit tests, and SQLite + provider-matrix integration tests (including
   soft-delete filter composition and write validation).
3. **Phase 3 (IMPLEMENTED):** `laranet install:multitenancy` on `InstallerSupport`, docs, and CLI
   tests.
4. **Phase 4:** End-to-end validation on a real application, full verification, and
   release on the shared version train (ADR-0008).

## Confirmation

- Unit tests for `ITenantContext`, `ClaimTenantResolver`, options binding, and
  fail-closed semantics.
- Integration tests for query-filter composition with soft delete, `IgnoreQueryFilters()`,
  save-time tenant validation, and all five database providers.
- CLI tests for `install:multitenancy` idempotency (`--dry-run`, `--force`, edited-file
  protection, package insertion, DbContext patch).
- Full suite, `dotnet format --verify-no-changes`, and all `verify-*.sh` scripts.
