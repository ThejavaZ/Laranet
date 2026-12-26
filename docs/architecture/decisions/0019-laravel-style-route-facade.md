# ADR-0019: Add a Laravel-style Route Facade in Laranet.Web

- **Status:** Accepted
- **Date:** 2026-12-20
- **Related:** [ADR-0005](../architecture/decisions/0005-intentionally-empty-core.md),
  [ADR-0006](0006-toolkit-with-framework-tooling.md),
  [ADR-0018](0018-generate-architecture-as-default-template.md)

## Context and Problem Statement

The `laranet` template already separates `Routes/Web.cs` from `Routes/Api.cs`, but the
generated files currently only register a conventional MVC route and attribute-routed
controllers. The developer experience goal is to declare routes with the same brevity
that makes Laravel pleasant, without replacing ASP.NET Core's endpoint routing or
introducing a second HTTP pipeline.

A new runtime capability also changes what the CLI can offer: once routes are declared
as data in source files, a command can list them without starting the application.

## Decision Drivers

- Keep the native .NET ecosystem: endpoints must be ordinary ASP.NET Core endpoints.
- Do not add a dependency to Core or to modules that do not need routing.
- Prefer a small, inspectable declaration model over a routing framework.
- Make route declarations testable without an HTTP server.
- Do not ship commands whose names imply behavior that does not exist.

## Considered Options

- **Add routing helpers to `Laranet.AspNetCore`.** Fewer packages, but that package is
  the Minimal API pagination adapter and would become a grab bag.
- **Add a new optional `Laranet.Web` package.** A clear home for routing and MVC-facing
  helpers, consumed only when wanted.
- **Generate a custom router and dispatcher.** Maximum Laravel resemblance, but it
  would duplicate HTTP concerns that ASP.NET Core already solves.

## Decision Outcome

Chosen option: **a new optional `Laranet.Web` package**.

- Its only runtime dependency is the `Microsoft.AspNetCore.App` shared framework.
- `Route.Get`, `Post`, `Put`, `Patch`, and `Delete` accept a `Delegate` through a generic
  overload, so lambdas and method groups both work. Declarations are collected in a
  scoped registry created by `MapLaranetRoutes(...)`; they are then mapped with
  `MapMethods` on the real `IEndpointRouteBuilder`.
- `Route.Group(prefix, group => ...)` prepends the prefix to nested declarations.
- Fluent conventions map to native builders: `Name` → `WithName`, `Middleware` →
  `AddEndpointFilter`, `RequireAuthorization` → the ASP.NET Core convention, and
  `WithMetadata` → endpoint metadata.
- No ambient state survives the `MapLaranetRoutes` call, and no state is shared between
  applications.
- `laranet route:list` reads `Routes/Web.cs` and `Routes/Api.cs` from the current
  project and prints the declared HTTP method, path, name, and source file, with an
  optional `--json` output. It uses a focused source reader, not reflection, Roslyn, or
  an application boot.

### Not part of this decision

- `route:clear` and `route:cache`: ASP.NET Core compiles endpoint routing; there is no
  route cache to invalidate. Commands with those names would be decorative.
- `Routes/Console.cs`: there is no application-level command runtime yet. The Laranet
  CLI is a separate dotnet tool.
- Replacing controllers or Minimal APIs. Existing generated code keeps working.
- A dependency from `Laranet` Core or `Laranet.Data` to `Laranet.Web`.

## Consequences

### Positive

- The DX is closer to Laravel while the runtime surface remains plain ASP.NET Core.
- The package is independently installable and does not affect existing applications.
- Route declarations are plain data in files, so the CLI can inspect them cheaply.

### Negative

- One more package to version, document, and pack with the others.
- The source reader understands a deliberately limited syntax; unusual dynamic route
  declarations will not appear in `route:list`. That limitation is documented.
- An ambient scope is needed for the facade; misuse outside `MapLaranetRoutes` fails
  with an actionable error instead of silently registering routes globally.

## Confirmation

The package's route declarations are verified with unit tests and a TestHost request,
and `route:list` is verified against generated `Routes/Web.cs` and `Routes/Api.cs`
files. The route syntax is demonstrated in the package README and the CLI guide.

## Amendments

- [ADR-0023: Idempotent CLI `install:*` Commands](0023-idempotent-cli-install-commands.md)
  (Accepted; implementation pending) applies the same "commands only for capabilities that already exist" rule
  to `install:permission`, reusing `GenerationWriter` and `GenerationManifest`.
