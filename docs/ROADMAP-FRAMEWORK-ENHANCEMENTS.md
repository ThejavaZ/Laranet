# Framework DX & Core Features Enhancements — Analysis

> **Status:** Analysis only. No implementation has been started. This document must be
> reviewed and approved before any production code, template, or CLI change is made.
>
> **Reference application:** `NexoSchool` (`/home/javiersg/Desarrollo/Pruebas/Nexo-Escolar/NexoSchool`),
> generated from the `laranet` template and extended with a real `Student` domain.

## 1. Scope and guiding principle

The goal is to remove repetitive infrastructure code that an ASP.NET Core developer
still writes in every Laranet application, without hiding ASP.NET Core or replacing its
native conventions:

- Automatic dependency injection registration by convention.
- An optional standardized HTTP response contract.
- Roles and permissions integrated with ASP.NET Core Identity and Authorization.
- CLI `install:*` commands that configure the above idempotently.
- Optional convenience base controller (`LaranetControllerBase`) for response helpers.

**Hard constraints from `AGENTS.md` and existing ADRs:**

- `Laranet` core stays intentionally empty (ADR-0005).
- Modules are optional and independently consumable (ADR-0002, ADR-0006).
- No `Result<T>`, `Error`, Repository, Unit of Work, CQRS, or custom exception hierarchy
  introduced "because they are common practices" (`AGENTS.md`, ADR-0005, ADR-0007).
- No new NuGet dependency merely for convenience; check .NET first (`AGENTS.md`).
- Native-first: do not replace DI, authentication, authorization, or HTTP primitives
  (ADR-0006, ADR-0010, ADR-0011, ADR-0012, ADR-0013).
- CLI generates ordinary, editable C# and does not become a runtime dependency
  (ADR-0004, ADR-0019); commands only exist for capabilities that actually work
  (`docs/roadmap/v5.md`, `docs/roadmap/v6.md`).

---

## 2. Current state (grounded in the code)

### 2.1 Packages and build gates

Thirteen production packages at `0.4.13`: `Laranet`, `Laranet.Data`,
`Laranet.EntityFrameworkCore`, `Laranet.AspNetCore`, `Laranet.AspNetCore.Validation`,
`Laranet.Http`, `Laranet.Web`, `Laranet.DependencyInjection`,
`Laranet.Permission`, `Laranet.Cli`, and three experimental `Laranet.Admin.*`.

- `Directory.Build.props`: `net10.0`, nullable enabled, implicit usings,
  `TreatWarningsAsErrors=true`, `GenerateDocumentationFile=true`, NuGet audit as errors.
- `Directory.Build.targets`: `EnablePackageValidation=true` with
  `PackageValidationBaselineVersion=0.4.9` for the seven "1.0 surface" packages
  (`Laranet`, `Laranet.Data`, `Laranet.EntityFrameworkCore`, `Laranet.AspNetCore`,
  `Laranet.AspNetCore.Validation`, `Laranet.Cli`, `Laranet.Http`). Additive public APIs
  are allowed; removals/signature changes fail `dotnet pack` with ApiCompat errors.
- `Laranet` (`src/Laranet/`) contains **no `.cs` files** (ADR-0005).
- `Laranet.Http` is an **outbound** `HttpClient` convenience layer with its own
  `HttpResult` / `HttpResult<T>` types (ADR-0010); it is not a server response system.

### 2.2 Dependency Injection today

| Location | What exists |
| --- | --- |
| `src/Laranet.AspNetCore.Validation/FluentValidationServiceCollectionExtensions.cs` | `AddLaranetValidation(params Assembly[])` — the **only** assembly-scanning DI registration in runtime packages; delegates to `services.AddValidatorsFromAssemblies(assemblies)`, plus registers `FluentValidationActionFilter`. |
| `src/Laranet.Http/Extensions/LaranetHttpServiceCollectionExtensions.cs` | `AddLaranetHttp(...)` → `IHttpClientBuilder`. |
| `src/Laranet.Admin.AspNetCore/AdminAspNetCoreExtensions.cs` | `AddLaranetAdmin(...)` with declarative `AdminRegistrationOptions` and `AddLaranetAdminAuthentication(...)`; uses `TryAdd*` (add-if-absent). |
| `src/Laranet.Admin/AdminResourceDiscovery.cs` | `DiscoverResources(Assembly)` — opt-in scanning of `[AdminResource]` metadata, not DI services. |
| `src/Laranet.Cli/Templates/Laranet/Config/ServicesConfig.tpl` | Manual `AddScoped<IUserRepository, UserRepository>()`, `AddScoped<IUserService, UserService>()`, `AddScoped<AdminSeeder>()`, `AddSingleton(TimeProvider.System)`, `AddSingleton<JwtTokenService>()`. |
| `src/Laranet.Cli/Templates/Laranet/Program.tpl` | Explicit one-line-per-concern index of `Add*Configuration(...)` calls. |

`NexoSchool/Config/ServicesConfig.cs` repeats the same pattern for `Student`:
four `AddScoped` pairs plus seeder, `TimeProvider`, and `JwtTokenService`.

`docs/concepts/dependency-injection.md` states there is no `AddLaranet()` method and no
registration helper in core; ADR-0014 rejects "Full magic"; `docs/roadmap/v6.md` §2.1
rejects assembly scanning by default for modules.

### 2.3 HTTP responses, errors, and pagination today

- `src/Laranet.AspNetCore/Extensions/PagedResultHttpExtensions.cs` — the **only** public
  type in `Laranet.AspNetCore`: `WritePaginationHeaders<T>` (`X-Total-Count`,
  `X-Page`, `X-Page-Size`, `X-Total-Pages`) and `ToHttpResult<T>`. Its README explicitly
  says it does **not** define a response envelope.
- `src/Laranet.Data/Pagination/PagedResult.cs` — immutable result with `Items`, `Page`,
  `PageSize`, `TotalCount`, `TotalPages`, `HasPreviousPage`, `HasNextPage`. Frozen API;
  `docs/roadmap/v6.md` forbids moving it into core or replacing it.
- `src/Laranet.AspNetCore.Validation` — `FluentValidationActionFilter` returns
  `BadRequestObjectResult(new ValidationProblemDetails(ModelState))` (HTTP **400**);
  `FluentValidationEndpointFilter` returns `Results.ValidationProblem(...)` (400).
- `src/Laranet.Cli/Templates/Laranet/App/Middleware/ErrorHandlingMiddleware.tpl` —
  catches exceptions, maps `ArgumentException`/`InvalidOperationException`/
  `KeyNotFoundException` → 400, others → 500, and renders the branded
  `Views/Home/Error.cshtml` page for requests that accept `text/html`
  (`ErrorPageRenderer`), or an RFC 7807-style `application/problem+json` with
  `type`, `title`, `status`, `traceId`, `code`, and `detail`/`stackTrace` in
  Development for API clients.
- `Config/AuthenticationConfig.tpl` — `JwtBearerEvents.OnChallenge` writes a 401
  `problem+json` body (`code: "auth.unauthenticated"`).
- `Config/ValidationConfig.tpl` — `services.AddLaranetValidation(typeof(ValidationConfig).Assembly)`.
- `App/Http/Controllers/UserController.tpl` and `NexoSchool/StudentController.cs` —
  native `Ok(...)`, `CreatedAtAction(...)`, `NotFound()`, `NoContent()`, plus
  `WritePaginationHeaders(Response)` and `PagedResult<T>` body.
- `docs/guides/error-handling.md` explicitly states Laranet does **not** introduce an
  error model, result wrapper, or exception hierarchy, and has a section "Why there is
  no `Result<T>`".
- `docs/guides/pagination.md` documents the native body and headers.

### 2.4 Roles and permissions today

- Generated apps register `AddIdentity<User, IdentityRole>` (`Config/AuthenticationConfig.tpl`),
  backed by `IdentityDbContext<User, IdentityRole, string>`. Identity already creates
  `AspNetRoles`, `AspNetRoleClaims`, and `AspNetUserRoles` in the initial migration.
  `AdminSeeder.tpl` creates an admin user but assigns no role.
- `JwtTokenService.tpl` accepts arbitrary caller-supplied claims; it does not map roles
  or permissions.
- **No** `Permission` entity, **no** Laranet role/permission tables or migrations,
  **no** custom `IAuthorizationHandler`/`IAuthorizationRequirement`, **no**
  `[Permission]` attribute, and **no** general-purpose permission service exist.
- Admin modules have an opt-in claim hook only: `AdminPermissionClaimTypes.Permission`
  (`"laranet_admin_permission"`), `IAdminAuthorization.AuthorizeAsync(...)`, and the
  internal `AdminAuthorizationPolicyProvider` (ADR-0016) that synthesizes
  `{Base}.{AdminOperation}` policies from `[AdminResource(PermissionPolicy = ...)]`.
  `AdminAuthentication` issues `ClaimTypes.Role = "Admin"` but no permission claims.
- `docs/architecture/ecosystem.md:74` lists `Laranet.Security` as **Out of scope**;
  ADR-0012, ADR-0013, ADR-0017, and `docs/roadmap/v6.md` §2.6 explicitly exclude a
  general authorization/role system and a `Laranet.Security` package. v6 §2.6 permits
  only optional permission-name conventions or an endpoint metadata attribute that
  defer to native ASP.NET Core authorization.

### 2.5 CLI install mechanics today

- `CliApplication.cs` registers commands; `MakeCommands.cs` includes `admin:install`.
- `AdminInstallRunner.cs` validates that `Laranet.Admin.AspNetCore` is present via
  `AdminPackageValidator`, then writes a single `Admin/README.md` with manual next steps.
  It **does not** add packages and **does not** edit `Program.cs`.
- Reusable idempotency infrastructure:
  - `GenerationWriter` + `GenerationManifest` (`.laranet/manifest.json`, SHA-256 hashes,
    `Missing` / `Untouched` / `Edited` / `Untracked` classification, `--force`, `--dry-run`).
  - `DatabasePackageInstaller.EnsureProvider(...)` — idempotent insertion of a
    `<PackageReference>` into the nearest `.csproj` (used only by `make:dbcontext`;
    no `--dry-run` and no manifest tracking).
  - `ProjectResolver`, `NamespaceResolver`, `CommandSymbols`, `CliGuard`, `CliStyle`.
  - `LaranetVersion.Current` reads the CLI assembly version (currently `0.4.13`).
  - `PackageCatalog` maps aliases to package IDs for `--with` (missing `Laranet.Web`).
- No `install:*` command exists. `docs/roadmap/v5.md` and v6 §2.7 require commands only
  for capabilities that already exist and forbid decorative commands.

### 2.6 Pre-existing documentation drift (fix during analysis approval, before coding)

| Document | States | Reality |
| --- | --- | --- |
| `docs/concepts/dependency-injection.md` | No `AddLaranet()`, no registration helper | `AddLaranetValidation`, `AddLaranetHttp`, `AddLaranetAdmin*` exist |
| `docs/api/validation.md` & ADR-0011 | No `AddLaranetValidation`, no MVC filter, no `FluentValidation.DependencyInjectionExtensions` | All implemented in `Laranet.AspNetCore.Validation` + `ValidationConfig.tpl` |
| `docs/development/cli-command-map.md:53` | "No generated file manifest exists yet" | `GenerationManifest.cs` implemented |
| `src/Laranet.AspNetCore/README.md` | No response envelope | Still true; may change if Feature 2 is approved |

---

## 3. Problems identified (from `NexoSchool`)

1. **Registration repetition:** `ServicesConfig.cs` grows one line per interface pair;
   forgetting a registration fails only at runtime. Scoped lifetime mistakes are
   dangerous because repositories capture a scoped `AppDbContext`.
2. **Inconsistent response shapes across endpoints:** `Index` returns a raw
   `PagedResult<T>` with headers, `Show`/`Update` return raw resources, `Store` returns
   `CreatedAtAction` with no message, `Destroy` returns 204 with no body, and errors
   are produced by three separate mechanisms (middleware, validation filter, JWT events).
   Frontend consumers must branch on body shape and status code.
3. **No permission model beyond `[Authorize]`:** there is no way to protect an endpoint
   by a named permission such as `students.view` or grant direct exceptions to a user,
   without writing a custom authorization handler in each application.
4. **No first-class way to opt into cross-cutting capabilities:** adding a Laranet
   module to an existing project is manual (package, DI, config, migrations) and
   `admin:install` currently only prints instructions.

---

## 4. Architecture proposed

### 4.1 Package layout (subject to ADR approval)

| Capability | Proposed location | Why |
| --- | --- | --- |
| DI convention scanning | **New optional package `Laranet.DependencyInjection`** (`net10.0`, only `Microsoft.Extensions.DependencyInjection.Abstractions`) | Cross-cutting (works in Web, worker, console); keeps `Laranet` core empty (ADR-0005) and `Laranet.AspNetCore` focused on HTTP (ADR-0019). |
| Response contract + helpers | **Additive APIs in `Laranet.AspNetCore`** (or separate `Laranet.AspNetCore.Responses` if the 1.0 surface must stay envelope-free) | Directly tied to ASP.NET Core result types; additive types are compatible with baseline `0.4.9`. A separate package is preferable if ADR-0006/AGENTS.md constraints are kept strict. |
| Roles & permissions | **New optional package `Laranet.Permission`** (depends on `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore`, `Laranet.Data` only if needed) | Concrete, distinct responsibility; reuses Identity instead of replacing it. Requires a new ADR amending the `Laranet.Security` out-of-scope decision for **permissions only** (still no authentication engine). |
| CLI `install:*` | `Laranet.Cli` (no runtime package) | Extends existing command/manifest architecture. |

**ADRs required before implementation:**

- ADR-0020 — Opt-in convention-based service registration (`AddLaranet()`).
- ADR-0021 — Optional standardized HTTP response envelope (explicitly addressing the
  current "no `Result<T>`" decision and RFC 7807 coexistence).
- ADR-0022 — Identity-based permission model (narrow amendment of ADR-0012/0013/0017
  and `ecosystem.md`; still no authentication or role replacement).
- ADR-0023 — Idempotent CLI `install:*` commands and csproj mutation.

### 4.2 Feature 1 — Automatic dependency injection

**Public API (proposed):**

```csharp
// Minimal opt-in (entry assembly by default):
builder.Services.AddLaranet();

// Explicit and configurable (recommended for large solutions):
builder.Services.AddLaranet(options =>
{
    options.Assemblies = [typeof(Program).Assembly];
    options.ScanRepositories = true;
    options.ScanServices = true;
    options.ScanValidators = false; // handled by AddLaranetValidation
    options.Exclude<AdminSeeder>();
    options.AllowMultipleImplementations = false;
});
```

**Registration rules:**

| Type | Convention | Lifetime |
| --- | --- | --- |
| Repository | Concrete `<Name>Repository` implementing `I<Name>Repository` | Scoped |
| Service | Concrete `<Name>Service` implementing `I<Name>Service` (and `I<Name>Service`-suffixed contracts) | Scoped |
| Validators | Left to `AddLaranetValidation` (no double registration) | — |
| `DbContext` | **Never** scanned | Explicit `AddDbContext<T>` |
| Stateless utilities (`TimeProvider`, `JwtTokenService`, `AdminSeeder`) | Not matched by convention | Explicit |

**Safety requirements:**

- `TryAddScoped` semantics: an explicit registration in `IServiceCollection` always wins;
  scanning never overrides developer intent (ADR-0014 "explicit wins").
- Ambiguity (two concrete implementations of one contract) throws an actionable
  `InvalidOperationException` listing both types unless an explicit registration or
  `AllowMultipleImplementations = true` exists.
- Skip abstract, generic, open-generic, compiler-generated, and nested types.
- Detect captive dependencies: refuse to register a convention Scoped type if the same
  contract is registered as Singleton by the caller.
- Entry-assembly default must be deterministic and testable (explicit overload with
  `params Assembly[]` required in unit tests).

**Stale docs to update:** `docs/concepts/dependency-injection.md`, ADR-0014 references.

### 4.3 Feature 2 — HTTP response system (optional)

**Core model (proposed, `Laranet.AspNetCore`):**

```csharp
public sealed class ApiResponse<T>
{
    public bool Success { get; init; }
    public int Code { get; init; }              // always the real HTTP status
    public string? Message { get; init; }
    public T? Data { get; init; }
    public object? Meta { get; init; }           // only for paged responses
    public IDictionary<string, string[]>? Errors { get; init; }
}
```

`PagedResult<T>` is **not** modified. A dedicated
`PagedApiResponse<TItem>` (or `ApiResponse<T>.FromPaged(...)` returning a type whose
`data` is `IReadOnlyList<TItem>` and `meta` is the paging metadata) produces the
proposed collection JSON. `WritePaginationHeaders` continues to emit `X-*` headers.

**Facades (proposed):**

```csharp
// Controllers (IActionResult):
return LaranetResponse.Ok(resource, message: "Student retrieved successfully.");
return LaranetResponse.Created(resource, message: "Student created successfully.");
return LaranetResponse.CreatedAtAction(nameof(Show), new { id }, resource);
return LaranetResponse.Success("Student deleted successfully.");   // HTTP 200
return LaranetResponse.NoContent();                                 // HTTP 204, empty
return LaranetResponse.NotFound("Student not found.");
return LaranetResponse.Fail("Unable to process request.");
return LaranetResponse.Validation(errors);                          // HTTP 422 by default
return LaranetResponse.Create(data, statusCode: 202, message: "...");

// Minimal APIs (IResult), same model:
return LaranetResults.Ok(resource);
```

`ApiResponse<T>` is serialization-only; `ApiResponseActionResultExtensions` and
`ApiResponseHttpResultExtensions` adapt it to `IActionResult` / `IResult`. No package
depends on a base controller.

**Invariants:**

- `Code` is derived from the produced `ObjectResult.StatusCode` / `HttpContext.Response.StatusCode`,
  never an independent manually supplied value that can drift.
- `NoContent()` emits no JSON body.
- `Created` / `CreatedAtAction` set `Location` and HTTP 201.
- Native `Ok`, `ProblemDetails`, `ValidationProblemDetails`, and `PagedResult<T>` bodies
  keep working; the envelope is **never** forced globally.
- Optional opt-in `UseLaranetResponses()` / filter for global exception and validation
  mapping; when disabled, the template's `ErrorHandlingMiddleware` and
  `Laranet.AspNetCore.Validation` keep emitting native `problem+json` (400/500).
- HTTP 422 for validation is opt-in; default remains ASP.NET Core's 400 to avoid
  breaking existing clients.

**Optional base controller:**

```csharp
public abstract class LaranetControllerBase : ControllerBase
{
    protected IActionResult Success(string? message = null, object? data = null) ...
    protected IActionResult Created(object? data, string? message = null) ...
    protected IActionResult NotFound(string? message = null) ...
    protected IActionResult ValidationError(IDictionary<string, string[]> errors) ...
    protected IActionResult NoContentResult() ... // delegates to NoContent()
}
```
Never mandatory; no generated CRUD magic.

**ADR conflict to resolve explicitly:** `AGENTS.md`, ADR-0005, ADR-0013,
`docs/guides/error-handling.md`, and `src/Laranet.AspNetCore/README.md` currently reject
an envelope/`Result<T>`. Approval of ADR-0021 must explicitly supersede those sections
for this *HTTP transport contract* (not a domain `Result<T>`), and document why a
consistent frontend contract outweighs the previous native-first position.

### 4.4 Feature 3 — Identity-based roles and permissions

**Data model (only three new tables; Identity is the source of truth for roles/users):**

| Table | Purpose | Key columns / constraints |
| --- | --- | --- |
| `AspNetRoles` (Identity, reused) | Role catalog | Existing |
| `AspNetUserRoles` (Identity, reused) | User ↔ role | Existing |
| `Permissions` (**new**) | Permission catalog (`"students.view"`) | `Id`, `Name` unique, `Description` |
| `RolePermissions` (**new**) | Role ↔ permission | `(RoleId, PermissionId)` unique composite, FKs to `AspNetRoles` and `Permissions` |
| `UserPermissions` (**new**) | Direct grants and explicit denials | `UserId`, `PermissionId`, `IsDenied` bool, unique `(UserId, PermissionId)`, FKs to `AspNetUsers` and `Permissions` |

**Do not create `Roles` or `UserRoles` tables** — that duplicates Identity and creates
two sources of truth. Role CRUD delegates to `RoleManager<IdentityRole>`.

**API (proposed):**

```csharp
await permissionService.AssignToRoleAsync("Administrator", "students.create");
await permissionService.RevokeFromRoleAsync("Administrator", "students.create");
await permissionService.AssignToUserAsync(userId, "students.delete");
await permissionService.DenyToUserAsync(userId, "students.delete");
var effective = await permissionService.GetEffectivePermissionsAsync(userId);
var allowed = await permissionService.HasPermissionAsync(userId, "students.view");

[Permission("students.view")]        // implements IAuthorizeData
[HttpGet]
public IActionResult Index() => ...
// Equivalent to [Authorize(Policy = "students.view")] via a policy provider
```

**Authorization & precedence:**

- `PermissionAuthorizationHandler` + `PermissionRequirement` integrated with native
  `IAuthorizationService`; a `PermissionPolicyProvider` maps policy names to
  requirements (same pattern as ADR-0016, explicit `AuthorizationOptions` wins).
- Effective permission precedence: **direct user denial > direct user grant > role
  grants > deny by default**. Multiple roles are unioned.
- Caching: `IMemoryCache` with an in-process epoch/version key incremented on every
  permission mutation; no distributed cache dependency. Document that multi-node
  deployments need a shared invalidation strategy (out of scope for 0.x).
- Deletion safety: deleting a role or permission cascades join rows only after an
  explicit service-level guard/warning; no silent orphan rows.

### 4.5 Feature 4 — CLI `install:permission`

```bash
laranet install:permission [--output <dir>] [--namespace <ns>] [--dry-run] [--force] [--migration]
```

Behavior:

1. Resolve project via `ProjectResolver`, namespace via `NamespaceResolver`.
2. Validate compatibility: target `net10.0`, version train aligned via `LaranetVersion.Current`,
   `Microsoft.AspNetCore.Identity.EntityFrameworkCore` present.
3. Add `PackageReference Include="Laranet.Permission" Version="<LaranetVersion.Current>"`
   idempotently (generalize `DatabasePackageInstaller` into `PackageInstaller` with
   `--dry-run` support).
4. Generate additive files via `GenerationWriter` + `GenerationManifest`:
   - `Config/PermissionConfig.cs` → `AddLaranetPermissions<TContext>()` (one line in `Program.cs`).
   - `Database/Configurations/Permission/...` (EF configurations for the three entities).
   - `Database/DbSets/PermissionDbSet.cs` (partial context extension).
   - `App/Http/Controllers/PermissionExample.cs` or `docs/PERMISSION.md` with usage.
5. Print next steps: add the `Program.cs` line, run
   `dotnet make:migration AddPermissions` / `dotnet ef migrations add AddPermissions`.
   **Never run or generate migrations automatically** unless `--migration` is explicitly
   passed (and even then only scaffold, never apply).
6. Idempotent on repeated runs: manifest hash protects edited files; package check
   prevents duplicate `<PackageReference>`; `--force` and `--dry-run` honored.

Deferred (do **not** implement now, per "commands only for features that already exist"):
`install:auth` (Identity + JWT are already in the flagship template),
`install:pagination` (`Laranet.Data` + headers are already wired).

---

## 5. Migration strategy

- All new public APIs are **additive**; no removal or signature change in the seven
  1.0-surface packages, so `PackageValidationBaselineVersion=0.4.9` stays valid.
- New packages (`Laranet.DependencyInjection`, `Laranet.Permission`) join the same
  version train (`0.5.x` or `0.4.x` per release decision) and are added to
  `PackageCatalog`, `ProjectTemplateCatalog` (`--with`), and `docs/packages/README.md`.
- Permission persistence uses a normal EF Core migration generated by the consuming
  app (`dotnet ef migrations add AddPermissions`), not an automatic runtime migration.
- CLI `install:*` never mutates an existing database.
- Update `docs/compatibility/migration-guide.md` with opt-in instructions and any
  template changes (e.g. `ServicesConfig.cs` simplification if DI scanning is adopted).

---

## 6. Testing strategy

| Layer | Tests |
| --- | --- |
| Unit | DI scanning rules (conventions, lifetimes, `TryAdd` precedence, ambiguity, exclusions, captive dependency guard); `ApiResponse<T>` invariant `Code == HTTP status`, 204 empty body, `PagedApiResponse` shape, header preservation; permission precedence and policy provider. |
| Integration (SQLite + WebApplicationFactory) | Controller responses with `LaranetResponse` + `[ApiController]` 400 vs opt-in 422; `ErrorHandlingMiddleware` coexistence; `PagedResult<T>` + `ApiResponse` JSON contract; permission authorization end-to-end with Identity roles + direct grants/denials + cache invalidation. |
| CLI | `install:permission` on a generated `laranet` project: dry-run, repeated runs (idempotency), edited-file protection, csproj package insertion, `--migration` gating, `doctor` compatibility check. |
| Compatibility | `dotnet pack` with baseline `0.4.9`, `verify-packages.sh`, `verify-templates.sh`, `verify-generators.sh`, `verify-crud-profiles.sh`. |
| Real application | Validate the approved phases on `NexoSchool` (Student controller + DI + permissions) before adopting them in the flagship template. |

---

## 7. Technical risks and dependencies

| Risk | Mitigation |
| --- | --- |
| Contradiction with ADR-0005/0006/0011/0012/0013/0017 and `AGENTS.md` | Explicit ADRs-0020..0023 approved **before** coding; document superseded sections. |
| Duplicate roles/permissions vs Identity | Reuse `IdentityRole`/`AspNetUserRoles`; only three new tables. |
| `code` field drifting from HTTP status | Derive status from `ObjectResult`/`HttpContext`, never independent. |
| Breaking existing clients with envelopes or 422 | Opt-in only; native responses and 400/ProblemDetails remain default. |
| Captive dependencies in DI scanning | Scoped-only convention for repository/service; explicit registration always wins; ambiguity errors. |
| Cache invalidation across nodes | In-process epoch now; document distributed limitation for 1.x. |
| CLI mutating csproj/Program.cs unsafely | Reuse `GenerationWriter`/`GenerationManifest`; generalize `DatabasePackageInstaller`; honor `--dry-run`; never auto-run migrations. |
| New dependencies | **None required.** Uses `Microsoft.Extensions.DependencyInjection.Abstractions`, `System.Text.Json`, `Microsoft.AspNetCore.Authorization`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore` — all already present in the solution. Avoid Scrutor/MediatR/etc. |

---

## 8. Implementation phases (only after approval)

1. **Phase 0 — ADRs and doc alignment (no behavior change) — COMPLETED:** drafted
   ADR-0020..0023 (all **Accepted** on 2026-12-25), added
   amendment notes to ADR-0005, 0011, 0012, 0013, 0014, 0017, 0019, and fixed drift in
   `docs/concepts/dependency-injection.md`, `docs/api/validation.md`,
   `docs/development/cli-command-map.md`, `docs/guides/error-handling.md`,
   `docs/architecture/ecosystem.md`, `docs/roadmap/v6.md`, and
   `src/Laranet.AspNetCore/README.md`.
2. **Phase 1 — Automatic DI (IN PROGRESS):** `Laranet.DependencyInjection`, tests,
   `AddLaranet()`/`AddLaranet(options)`, `PackageCatalog`, `--with di`, template
   `ServicesConfig.cs` simplification (keeping explicit registrations for non-convention
   types), validate on `NexoSchool`.
3. **Phase 2 — HTTP responses (COMPLETED):** `ApiResponse<T>`, `PagedApiResponse<T>`,
   `LaranetResponse`/`LaranetResults`, optional `LaranetControllerBase`, opt-in global
   mapping, tests, docs and examples.
4. **Phase 3 — Permissions (COMPLETED):** `Laranet.Permission` (entities, EF configuration,
   `IPermissionService`, `[Permission]`, handler, policy provider, cache), tests,
   Identity integration.
5. **Phase 4 — CLI & templates (COMPLETED):** `install:permission`, generalized
   idempotent `PackageInstaller`, CLI and guide docs, changelog, full verification suite.
   `PackageCatalog`, CI, and release-manifest wiring for the three new packages
   (`Laranet.DependencyInjection`, `Laranet.Permission`, `Laranet.Web`) are deferred to
   the next release so generated projects keep referencing published versions.
6. **Phase 5 — Release (PENDING):** version bump (`0.4.13`), catalog/CI wiring, docs
   update, tag/release only on explicit instruction.

Each phase is a small, reviewable commit/PR with `dotnet test`, `dotnet format
--verify-no-changes`, and the relevant `verify-*.sh` scripts.

---

## 9. Acceptance criteria

- **DI:** `builder.Services.AddLaranet()` registers `IStudentRepository → StudentRepository`
  and `IStudentService → StudentService` as Scoped in `NexoSchool`; explicit registrations
  win; ambiguity fails fast; `DbContext` is never auto-registered; no duplicate validators.
- **Responses:** `LaranetResponse.Ok/Created/Success/NotFound/Fail/NoContent` produce the
  proposed JSON with `code == HTTP status`; `PagedResult<T>` metadata appears under `meta`
  while `X-*` headers remain; 204 has no body; native `Ok`/`ProblemDetails` still work
  untouched; 422 validation is opt-in.
- **Permissions:** `[Permission("students.view")]` authorizes via native ASP.NET Core
  policies using `IdentityRole` + `Permissions`/`RolePermissions`/`UserPermissions`;
  direct denial overrides role grant; cache invalidates on writes; no `Roles`/`UserRoles`
  duplicate tables.
- **CLI:** `laranet install:permission` is idempotent, supports `--dry-run`/`--force`,
  adds the package and additive config files, never auto-migrates, and passes
  `verify-generators.sh` / `verify-templates.sh`.
- **Compatibility:** `dotnet pack` passes against baseline `0.4.9`; core stays empty;
  no new third-party NuGet dependencies; ADRs and docs match the implementation.

---

## 10. Open decisions for approval

1. **Package placement:** Accept `Laranet.DependencyInjection` and `Laranet.Permission`
   as new optional packages (ADR-0019 pattern), or keep DI/responses inside
   `Laranet.AspNetCore` to avoid new packages?
2. **Response envelope:** Explicitly supersede the "no `Result<T>` / native-first"
   decision (ADR-0005/0013, `docs/guides/error-handling.md`) for an opt-in HTTP
   transport envelope, or keep `docs/guides/error-handling.md` native-only and ship the
   envelope solely as an optional helper package?
3. **Validation status:** 422 opt-in (recommended) vs. replacing 400 globally?
4. **Permission naming:** `[Permission("...")]` with a policy provider vs. only
   `[Authorize(Policy = "...")]` plus a helper service?
5. **Default template adoption:** Apply Phase 1/2 changes to `laranet new` immediately
   after validation, or keep them opt-in until `1.0`?
