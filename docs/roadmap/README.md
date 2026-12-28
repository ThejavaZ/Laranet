# Laranet — Roadmap

> A modular .NET application framework built on native conventions.

**Guiding principle:** Don't make .NET look like Laravel. Make .NET feel better to work with.

## Version roadmaps

The roadmap is organized by release so completed and future work stay separated.

| Version | Scope | Status |
| --- | --- | --- |
| [Version 1](v1.md) | Core, Data, EntityFrameworkCore, AspNetCore, and CLI; first public release | Released `0.1.1` |
| [Version 2](v2.md) | Adoption, provider verification, feedback-gated depth, and 1.0 readiness | In progress |
| [Version 3](v3.md) | Application experience: standards, templates, CRUD generation, EF conventions, validation, and doctor | In progress |
| [Version 4](v4.md) | Application surface: optional admin panel, web/Blazor templates, and optional adapters | Postponed; graduates in `1.x` |
| [Version 5](v5.md) | First stable release: `1.0.0`, release integrity, data experience, and enterprise template | In progress; analyzers and enterprise template deferred to `1.1` |
| [Version 6](v6.md) | Post-`1.0` application capabilities in `1.x`: modules, resources, events, jobs, authentication, and permissions | Direction (not scheduled) |

## Project vision

Laranet improves the developer experience in the .NET ecosystem through expressive
APIs, reusable abstractions, project templates, productivity tools, and optional
integrations.

It should:

- Reduce repetitive and unnecessarily verbose code.
- Preserve C#'s strong typing and .NET conventions.
- Work naturally with LINQ, Dependency Injection, EF Core, and ASP.NET Core.
- Provide useful conventions without imposing mandatory architecture.
- Generate ordinary, editable C# code.
- Keep integrations modular and independently consumable.

Laranet is a **modular application framework built on native .NET**. Packages remain
independently consumable, while `laranet new` provides the recommended application
architecture and the CLI supports the full development workflow.

## Non-negotiable principles

1. **Native .NET first:** use existing platform capabilities instead of reinventing them.
2. **Developer experience:** APIs should be intuitive, consistent, and easy to discover.
3. **Modularity:** optional integrations must not become mandatory dependencies.
4. **Provider neutrality:** generic data abstractions must not depend on a specific database provider.
5. **No unnecessary abstractions:** don't introduce repositories, units of work,
   result wrappers, or base classes without a concrete justification. Opt-in
   exceptions are documented by [ADR-0020](../architecture/decisions/0020-opt-in-convention-based-service-registration.md),
   [ADR-0021](../architecture/decisions/0021-optional-http-response-envelope.md),
   [ADR-0022](../architecture/decisions/0022-identity-based-permission-model.md), and
   [ADR-0023](../architecture/decisions/0023-idempotent-cli-install-commands.md).
6. **Editable generated code:** CLI output must be normal C#.
7. **Testability:** public functionality needs unit tests and integration tests where applicable.
8. **Documentation:** public APIs need examples and clear behavior contracts.
9. **Compatibility:** package dependencies and supported .NET versions must be explicit.
10. **Incremental development:** every feature must justify its place in the toolkit.

## Planned package ecosystem

| Package                       | Responsibility                                   | Status                     |
| ----------------------------- | ------------------------------------------------ | -------------------------- |
| `Laranet`                     | Core abstractions and shared functionality       | Published (`0.4.15`); intentionally empty |
| `Laranet.Data`                | Query extensions, pagination, searching, sorting | Published (`0.4.15`) |
| `Laranet.EntityFrameworkCore` | EF Core integration, async query execution, and optional conventions | Published (`0.4.15`) |
| `Laranet.AspNetCore`          | ASP.NET Core integration                         | Published (`0.4.15`) |
| `Laranet.Cli`                 | Project and code generation commands             | Published (`0.4.15`) |
| `Laranet.Http`                | Optional convenience layer over `HttpClient` with safe retries | Published (`0.4.15`) |
| `Laranet.AspNetCore.Validation` | Optional FluentValidation integration for Minimal APIs and MVC | Published (`0.4.15`) |
| `Laranet.Web` | Laravel-style route facade over native endpoint routing | Published (`0.4.15`) |
| `Laranet.DependencyInjection` | Optional convention-based service registration | Published (`0.4.15`) |
| `Laranet.Permission` | Optional Identity-based permissions over ASP.NET Core Authorization | Published (`0.4.15`) |
| `Laranet.Analyzers`           | Optional Roslyn diagnostics                      | Planned for Version 5     |
| `Laranet.Admin`               | Experimental provider-neutral admin contracts   | Prototype; V4 candidate |
| `Laranet.Admin.AspNetCore`    | Razor-based admin UI                             | Candidate for Version 4   |
| `Laranet.Modules`             | Modular monolith composition                     | Version 6 candidate; not scheduled |
| `Laranet.Application`         | Application-level utilities, only if justified   | Not scheduled             |

Packages should remain independently consumable. Shared package versions follow
[ADR-0008](../architecture/decisions/0008-runtime-and-tooling-versioning.md): one
release train by default, with a documented exception process.

## Branding and identity

- [x] Incorporate the Laranet logo into the README.
- [x] Establish a consistent visual identity.
- [x] Add package and documentation branding.
- [x] Prepare logo assets in appropriate formats.
- [x] Document logo usage and asset locations.

See [Branding](../branding.md) for the asset inventory and usage guidelines.

## AI-assisted development workflow

AI tools such as DeepSeek, Claude, and OpenCode can assist with research, implementation, code review, and testing.

They must follow this workflow:

1. **Understand:** inspect the relevant source code, project instructions, and architecture.
2. **Analyze:** identify the problem and its actual causes.
3. **Propose:** present the intended changes before implementing them.
4. **Review:** explain affected files, design decisions, dependencies, risks, and tests.
5. **Authorize:** wait for explicit approval from the project maintainer.
6. **Implement:** modify only the approved scope.
7. **Verify:** execute relevant builds and tests.
8. **Report:** summarize modifications, test results, and remaining concerns.

AI tools must not:

- Change architectural decisions without approval.
- Add dependencies without justification.
- Introduce unnecessary abstractions.
- Modify unrelated files.
- Remove tests to make a build pass.
- Claim tests passed without executing them.
- Treat their own recommendations as project requirements.

## Feature completion criteria

A feature is not complete merely because it compiles.

Before marking it complete, verify:

- [ ] Public API and behavior are defined.
- [ ] Implementation follows project principles.
- [ ] Unit tests cover expected behavior and edge cases.
- [ ] Integration tests exist where provider behavior matters.
- [ ] XML documentation is complete.
- [ ] Dependencies are justified.
- [ ] No unintended architectural coupling exists.
- [ ] Build and tests pass.
- [ ] Documentation and changelog are updated when appropriate.

## Current project state

**Current focus:** Version 5 — the `1.0.0` release.

Completed: Sprints 17 (EF Core conventions), 18.1–18.3 (`Laranet.Http`, Validation),
18.4–18.5 (CQRS, database and configuration generators), 19 (`laranet doctor`), 21
(1.0 readiness), and 21.5 (CRUD introspection hardening). The provider compatibility
suite runs in CI against SQLite, SQL Server, PostgreSQL, MySQL, and MariaDB, and the
template, CRUD profile, and generated-code checks build every CLI command with
`--warnaserror`.

Two gates remain before `1.0.0`, and both need external input rather than more code:
Sprint 20 (validate against a real application) and the Version 2 feedback review.

The `0.4.11` release (2026-12-25) introduced the interactive project wizard,
convention-based DI, and Identity-based permissions. The `0.4.12` release
(2026-12-26) added the idempotent Admin installation experience. The `0.4.14` release
carries fourteen packages (including `Laranet.Mail`): `Laranet` (intentionally empty),
`Laranet.Data`, `Laranet.EntityFrameworkCore`, `Laranet.AspNetCore`,
`Laranet.AspNetCore.Validation`, `Laranet.DependencyInjection`, `Laranet.Web`,
`Laranet.Permission`, `Laranet.Cli`, `Laranet.Http`, and the
experimental `Laranet.Admin`, `Laranet.Admin.AspNetCore`, and
`Laranet.Admin.EntityFrameworkCore`. The previous published line was `0.4.11`.

[Version 4](v4.md) — the admin panel — is **postponed**: it stays experimental on
`0.x` and graduates in `1.x`, so it no longer gates `1.0.0`. Its sprints remain open
in that roadmap.

[Version 5](v5.md) is the first stable release, planned as `1.0.0`: a small, frozen
runtime surface with release integrity, the Data Experience improvements, a bounded
diagnostics catalog, and an enterprise template. [Version 6](v6.md) is a direction,
not a commitment: modules, API resources, domain events, and background jobs may be
added in `1.x` only when a real application justifies them. Permissions are no longer
a Version 6 candidate: they moved into the `0.4.x` line after validation in a real
application, as recorded by [ADR-0022](../architecture/decisions/0022-identity-based-permission-model.md).

**Long-term objective:** build a modular, extensible, developer-friendly toolkit that makes working with .NET more productive without sacrificing what makes .NET good.
