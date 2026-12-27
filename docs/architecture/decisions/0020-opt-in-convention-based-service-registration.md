# ADR-0020: Add Opt-in Convention-Based Service Registration

- **Status:** Accepted
- **Date:** 2026-12-25
- **Related:** [ADR-0005](0005-intentionally-empty-core.md),
  [ADR-0006](0006-toolkit-with-framework-tooling.md),
  [ADR-0014](0014-reduce-registration-ceremony.md),
  [Enhancements analysis](../../ROADMAP-FRAMEWORK-ENHANCEMENTS.md)

## Context and Problem Statement

Generated applications register every service pair by hand in `Config/ServicesConfig.cs`:

```csharp
services.AddScoped<IUserRepository, UserRepository>();
services.AddScoped<IUserService, UserService>();
```

A real application (`NexoSchool`) repeats the same four lines for its domain entity, plus
seeder, `TimeProvider`, and `JwtTokenService`. Forgetting one line fails at runtime,
and an incorrect lifetime can capture a scoped `AppDbContext` inside a singleton.

At the same time, `docs/concepts/dependency-injection.md` states that Laranet has no
`AddLaranet()`, ADR-0014 rejects "full magic", and ADR-0006 forbids replacing the native
container. Existing runtime packages only scan assemblies when the caller passes them
explicitly (`AddLaranetValidation(params Assembly[])`, `DiscoverResources(Assembly)`).

## Decision Drivers

- Eliminate repetitive scoped registrations without hiding `IServiceCollection`.
- Preserve the native container and explicit-wins semantics (ADR-0014).
- Keep `Laranet` core empty (ADR-0005).
- Never produce captive-dependency or ambiguous-registration bugs silently.
- Do not add a third-party scanning dependency when reflection over an explicit
  assembly is sufficient.

## Considered Options

- **Do nothing; keep manual lines.** Predictable, but the repetition is exactly the DX
  problem observed in real applications.
- **Add a screening helper to `Laranet` core.** Rejected: violates ADR-0005 and ADR-0001.
- **Introduce Scrutor or another scanning package.** Rejected: unnecessary dependency
  (`AGENTS.md`) for a small, well-defined convention.
- **New optional `Laranet.DependencyInjection` package with opt-in `AddLaranet()`.**
  Chosen: distinct responsibility, no dependency on ASP.NET Core or EF Core, works in
  Web, worker, and console hosts.

## Decision Outcome

Chosen option: **a new optional `Laranet.DependencyInjection` package**, consumed only
when the developer opts in (initially via `--with di`, not forced by `laranet new`):

```csharp
builder.Services.AddLaranet();

builder.Services.AddLaranet(options =>
{
    options.Assemblies = [typeof(Program).Assembly];
    options.ScanRepositories = true;
    options.ScanServices = true;
    options.Exclude<AdminSeeder>();
});
```

### Registration rules

| Convention | Lifetime |
| --- | --- |
| Concrete `<Name>Repository` implementing `I<Name>Repository` | Scoped |
| Concrete `<Name>Service` implementing `I<Name>Service` | Scoped |
| Validators | Left to `AddLaranetValidation`; never double-registered |
| `DbContext` | Never scanned; explicit `AddDbContext<T>` |
| Utilities (`TimeProvider`, `JwtTokenService`, `AdminSeeder`) | Not matched by convention; explicit |

### Safety rules

- Registration uses `TryAddScoped`: an explicit registration in `IServiceCollection`
  always wins, and repeated `AddLaranet()` calls do not duplicate entries.
- Abstract, generic, open-generic, nested, and compiler-generated types are skipped.
- Two concrete implementations of one contract fail fast with an actionable
  `InvalidOperationException` unless an explicit registration exists or
  `AllowMultipleImplementations = true`.
- Registering a Scoped convention implementation over an explicit Singleton contract
  fails instead of silently allowing a captive dependency.
- The parameterless overload scans the entry assembly; an explicit
  `AddLaranet(params Assembly[])` overload is available for tests and multi-assembly
  solutions.

### Not part of this decision

- Replacing `Microsoft.Extensions.DependencyInjection` or owning the application host.
- Auto-registering `DbContext`, validators, HTTP clients, or admin resources.
- Changing the existing `AddLaranetValidation`, `AddLaranetHttp`, or `AddLaranetAdmin*`
  APIs.

## Consequences

### Positive

- Removes one line per repository/service pair while keeping `ServicesConfig.cs` as
  the explicit home for non-convention registrations.
- Lifetime and ambiguity mistakes become explicit startup errors instead of runtime
  scope bugs.
- Independent package; core stays empty and no new third-party dependency is added.

### Negative

- One more package to version, document, and pack with the version train.
- Convention scanning adds a small startup cost and requires clear documentation about
  what is and is not registered.
- `docs/concepts/dependency-injection.md` and ADR-0014 references must be updated to
  describe the opt-in helper without claiming hidden magic.

## Confirmation

Unit tests cover conventions, lifetimes, `TryAdd` precedence, exclusions, ambiguity,
captive-dependency detection, and repeated calls. Integration tests verify the
generated `laranet` template and `NexoSchool` start with the convention registrations
and that explicit registrations override them.
