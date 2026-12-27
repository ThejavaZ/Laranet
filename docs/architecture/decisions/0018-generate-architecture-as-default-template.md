# ADR-0018: Generate the Application Architecture as the Default Project Template

- **Status:** Accepted
- **Date:** 2026-12-19
- **Amends:** [ADR-0007](0007-simple-generation-profile.md) — scopes it to code
  generation, so it no longer constrains project scaffolding.
- **Updates:** [ADR-0006](0006-toolkit-with-framework-tooling.md) — its historical
  package-boundary constraints remain, while the current positioning is framework
  by template.
- **Related:** [ADR-0004](0004-editable-generated-code.md),
  [ADR-0005](0005-intentionally-empty-core.md),
  [ADR-0017](0017-optional-standalone-admin-authentication.md)

## Context and Problem Statement

Laranet's packages are usable alone, but a new project still starts from nothing:
the developer chooses folders, wires configuration, and re-derives the same
structure in every application. The direction document for Version 5 states the
intention as **"toolkit por paquetes, framework por plantilla"** — packages remain
independently installable, while `laranet new` produces a complete architecture
rather than a bare API.

That creates two tensions with accepted decisions:

1. **ADR-0007** makes the `simple` profile the default and explicitly excludes
   repositories and service interfaces from generated code.
2. **ADR-0006** recorded Laranet as a toolkit with framework-like tooling. Making a
   full architecture the default established the current framework-by-template
   identity without replacing the native .NET lifecycle.

There is also a practical question: the direction had never been executed. It was
validated by hand in a real project before being proposed here.

## Decision Drivers

- A default should already compile, run, and be structured — not merely be small.
- Generated code is owned by the developer (ADR-0004): structure that can be deleted
  is not a cage.
- Packages must stay independently consumable (ADR-0005, ADR-0006).
- Every decision below should be one a reviewer can disagree with and change.
- The prototype must be the evidence, not the aspiration.

## Considered Options

- **Keep the bare default.** Every application re-derives the architecture, and the
  structure Laranet recommends is never actually exercised.
- **Ship a full architecture as the default.** New projects start structured; the cost
  is a larger template to maintain and more surface to support.
- **Ship the architecture behind a flag.** `laranet new --full`. Safe, but the
  recommended path then requires knowing that the flag exists.

## Decision Outcome

Chosen option: **ship the full architecture as the default**, with the simple project
remaining available as an explicit choice.

### Scoping ADR-0007

ADR-0007 governs **what `make:crud` generates for one operation**. It still holds:
the generator defaults to the `simple` profile and does not emit repositories or
service interfaces unless asked.

ADR-0018 governs **what `laranet new` scaffolds for a project**: folders, configuration
files, routes, and base types. Those are files the developer edits and owns, not
per-operation boilerplate, so they are not covered by ADR-0007's exclusion.

The two decisions do not overlap once the boundary is stated: *scaffolding is
structure, generation is code*.

### The template's fixed decisions

These emerged from validating the direction in a real project; each one was a defect
before it became a rule.

| Decision | Why |
| --- | --- |
| `User : IdentityUser`, one table | A separate `User : Entity` plus `AspNetUsers` left two user tables with no key between them: registering created credentials with no business record, and CRUD created a record with no credentials. Identity already supports a custom user type, so the domain fields move onto it. |
| Identity owns credentials | The domain user carries no password, hash, or remember-token. One source of truth for a secret. |
| `Entity` remains the base for other entities | Only the credential-holding type is special. |
| Filtered unique indexes on soft-deletable tables | `WHERE IsDeleted = 0`, otherwise a soft-deleted row keeps its address forever. |
| Both soft-delete registrations | The interceptor and the query filter run at different phases; missing one is now a runtime error rather than a silent bug. |
| Scoped lifetime for anything touching `DbContext` | The prototype crashed at startup because a repository was registered as a singleton. |
| A local `dotnet-ef` tool | The global tool was a major version ahead of EF Core. |
| EF commands use `--output-dir Database/Migrations` | EF defaults to `Migrations/`, which contradicts the structure. |
| The template is named `laranet` and is the default | `laranet new <name>` scaffolds the full architecture; `minimal-api` remains an explicit `--template` choice. |
| Domain code ships as `STUB — replace` examples | The template owns the framework layer; the example user surface and base types are marked for replacement instead of pretending to be a domain. |
| `--with` resolves packages through a catalog | A fixed set of boolean flags does not scale past the original three packages; names or full Laranet package identifiers are accepted. |
| SQLite is the default provider | A generated project runs without a server and keeps its file under `Database/`. SQL Server, PostgreSQL, MySQL, and MariaDB are selectable with `--database`; each ships its own provider package and migration. MySQL and MariaDB use nullable active-row columns because they lack partial indexes. |
| Dockerfile and CI workflow included | A generated project is runnable and checked in the same step it is created. |
| `Welcome.cshtml` shared by `laranet` and `mvc`, with `Routes/Web.cs` and `Routes/Api.cs` | The first `dotnet run` shows a useful page, and web and API registration stay separate without a routing runtime to maintain. |

### Not part of this decision

- A runtime framework, interception pipeline, or custom base `DbContext`.
- Repository or unit-of-work as a mandatory pattern; the template may scaffold one, but
  deleting it must remain trivial.
- Any change to the package dependency graph or to ADR-0005.

## Consequences

### Positive

- The recommended structure is the structure that is tested, so it cannot drift from
  the documentation.
- New applications inherit the decisions that were paid for during validation instead
  of rediscovering them.
- The architecture stays ordinary C#: every file can be edited or deleted
  (ADR-0004), so the template is a starting point rather than a runtime contract.

### Negative

- The template is now a maintained artifact with its own surface; changes to it need
  the same discipline as library changes.
- Applications that want the bare project must opt out explicitly.
- The validation evidence is a single prototype. Until a second application uses it,
  the template carries one data point.

## Confirmation

The direction was executed by hand in a real project before this ADR was written.
Eleven findings are recorded in that project's validation notes, and each one became a
rule in the table above rather than a silent fix. The `laranet` template implements the
decision; `verify-templates.sh` packs the packages under test into a temporary feed and
builds every template with warnings as errors, so CI reproduces it. Running it in a
second application remains the open gate.

## Related Decisions

- [ADR-0004: Generate Ordinary, Editable C#](0004-editable-generated-code.md)
- [ADR-0005: Keep the Core Package Intentionally Empty](0005-intentionally-empty-core.md)
- [ADR-0006: Toolkit with Framework Tooling](0006-toolkit-with-framework-tooling.md)
- [ADR-0007: Default to the Simplest Generation Profile](0007-simple-generation-profile.md)
- [ADR-0017: Optional Standalone Admin Authentication](0017-optional-standalone-admin-authentication.md)
