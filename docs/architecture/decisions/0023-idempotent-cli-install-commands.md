# ADR-0023: Idempotent CLI `install:*` Commands

- **Status:** Accepted
- **Date:** 2026-12-25
- **Related:** [ADR-0004](0004-editable-generated-code.md),
  [ADR-0019](0019-laravel-style-route-facade.md),
  [ADR-0022](0022-identity-based-permission-model.md),
  [Enhancements analysis](../../ROADMAP-FRAMEWORK-ENHANCEMENTS.md)

## Context and Problem Statement

Adding an optional Laranet capability to an existing project is currently manual: add a
`<PackageReference>`, add a registration method to `Program.cs`, add EF configurations,
and generate a migration. `laranet admin:install` only validates that
`Laranet.Admin.AspNetCore` is present and writes `Admin/README.md` with manual steps;
it does not mutate the project.

`GenerationWriter` + `GenerationManifest` (`.laranet/manifest.json` with SHA-256 hashes)
already protect generated files from accidental overwrite, and `DatabasePackageInstaller`
is an idempotent `<PackageReference>` mutator used only by `make:dbcontext`, without
`--dry-run` or manifest participation.

The `install:permission` command must install `Laranet.Permission` (ADR-0022) into an
existing project idempotently, without surprising edits or automatic database changes.

## Decision Drivers

- Generated code stays ordinary, editable C# with no runtime dependency on the CLI
  (ADR-0004).
- Commands exist only for capabilities that already work (ADR-0019, `docs/roadmap/v5.md`,
  `docs/roadmap/v6.md` §2.7).
- Repeated execution must not duplicate files, registrations, or package references.
- Never apply migrations automatically without explicit authorization.
- Reuse existing CLI infrastructure instead of creating a second file-writing mechanism.

## Considered Options

- **Write an installer that regenerates `Program.cs` and `.csproj` from scratch.**
  Rejected: destroys user edits and conflicts with `GenerationManifest`.
- **Only print manual steps (current `admin:install` model).** Safe, but does not
  remove the repetitive work the command is meant to solve.
- **Additive files via `GenerationWriter` + a generalized idempotent package installer.**
  Chosen.

## Decision Outcome

Chosen option: **`laranet install:permission` with additive files and idempotent csproj
mutation**, built on the existing CLI foundation.

### Behaviour

1. Resolve the project with `ProjectResolver` and namespace with `NamespaceResolver`.
2. Validate compatibility: `net10.0`, Identity EF Core present, version train aligned
   with `LaranetVersion.Current`.
3. Add `PackageReference Include="Laranet.Permission" Version="<LaranetVersion.Current>"`
   idempotently by generalizing `DatabasePackageInstaller` into `PackageInstaller` with
   `--dry-run` support.
4. Generate additive files through `GenerationWriter` + `GenerationManifest`:
   - `Config/PermissionConfig.cs` exposing `AddLaranetPermissions<TContext>()`
     (one line for the developer to add in `Program.cs`).
   - `Database/Configurations/Permission/` EF configurations.
   - `Database/DbSets/PermissionDbSet.cs` partial context extension.
   - Usage example in generated documentation.
5. Print next steps (the single `Program.cs` line and the `dotnet ef migrations add`
   command). **Never run migrations**; a `--migration` flag may scaffold a migration
   file only when explicitly supplied.

### Idempotency rules

- Files: `GenerationWriter` leaves `Untouched` files alone, protects `Edited`/`Untracked`
  files unless `--force` or interactive confirmation, and honours `--dry-run`.
- Packages: check for an existing `<PackageReference>` before insertion; version comes
  from `LaranetVersion.Current`; no duplicate entries on repeated runs.
- `Program.cs` and `Config/DatabaseConfig.cs` are **not** edited automatically; the
  developer adds the documented line, matching the "one line per concern" convention.
- The Identity `DbContext` **is** patched with targeted, idempotent insertions
  (`IPermissionDbContext`, three `DbSet` properties, and
  `modelBuilder.ApplyLaranetPermissions()`) so the generated `PermissionConfig.cs`
  never leaves the project in a non-compiling state.
- `--endpoints` generates optional authenticated role/permission endpoints and a
  read-only Identity inspection endpoint (`/api/audit/identity`, tokens masked),
  built on native `RoleManager<IdentityRole>` and `IPermissionService`.
- `PackageCatalog` is updated with `Laranet.Web` and the new packages
  (`Laranet.DependencyInjection`, `Laranet.Permission`).

### Commands explicitly out of scope

- `install:auth`: Identity + JWT are already part of the flagship template.
- `install:pagination`: `Laranet.Data` pagination and headers are already wired in the
  template.
- Any `install:*` command whose runtime capability has not been implemented and
  accepted by ADR.

## Consequences

### Positive

- One command configures a real, previously implemented capability in an existing
  project without overwriting user code.
- Shared idempotent infrastructure benefits future installers and `make:dbcontext`.
- No surprise migrations or hidden rewriting of `Program.cs`.

### Negative

- Requires generalizing `DatabasePackageInstaller` and adding CLI tests for dry-run,
  repeated runs, edited-file protection, and package insertion.
- One more command to document in the CLI guide, command map, package README, and
  `list` output.

## Confirmation

Integration tests run `install:permission` twice on a generated `laranet` project
(with and without `--dry-run`/`--force`) and assert package count, file hashes,
`Program.cs` untouched, and no migration applied. Full `verify-generators.sh`,
`verify-templates.sh`, and `verify-packages.sh` pass.

## Implementation note

`laranet install:permission` and the generalized `PackageInstaller` are implemented on
`main` (seven new CLI tests). `PackageCatalog`, CI packing, and release workflows are
wired at release time so generated projects only reference published versions.
