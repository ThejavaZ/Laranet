# Support Policy

## 1. Introduction

Laranet aims to provide reliable and predictable compatibility with the .NET ecosystem.

This document defines the project's supported .NET versions, compatibility expectations, and general support principles.

The support policy will evolve as Laranet gains functionality and additional integrations.

## 2. Supported .NET Versions

Laranet initially targets:

| .NET Version   | Support Status    |
| -------------- | ----------------- |
| .NET 10        | Supported         |
| Other versions | Not yet supported |

.NET 10 is the initial development and release target.

Additional target frameworks may be introduced when they can be properly implemented, tested, and maintained.

A new .NET release does not automatically become a supported Laranet target.

## 3. SDK and Runtime Compatibility

The .NET SDK and .NET Runtime serve different purposes.

- The **SDK** is used to develop, build, test, and package Laranet.
- The **Runtime** is used to execute applications built with Laranet.

The repository may pin a specific SDK version through `global.json` to ensure consistent development environments.

However, SDK pinning does not necessarily mean that applications must use that exact SDK version in production.

Runtime requirements are determined by the target frameworks and dependencies of each distributed package.

## 4. Integration Compatibility

Optional integrations must document their supported dependency versions.

For example:

- Laranet.EntityFrameworkCore must document compatible Entity Framework Core versions.
- Laranet.AspNetCore must document compatible ASP.NET Core and .NET versions.
- The current release train supports .NET 10, ASP.NET Core 10, and EF Core 10.

Integrations should use compatible dependency versions and avoid introducing unnecessary framework dependencies.

Compatibility must be validated through automated tests whenever practical.

## 5. Compatibility Guarantees

Laranet aims to maintain the following guarantees:

- Public APIs should behave consistently within compatible releases.
- Supported target frameworks must pass the project's validation process.
- Breaking changes must be documented.
- Deprecated APIs should provide migration guidance whenever appropriate.
- Optional integrations must not introduce unexpected dependencies into unrelated packages.

Compatibility guarantees apply to officially supported package versions and documented target frameworks.

### Published versions

The current release line is `0.4.x`:

| Version | Packages | Status |
| --- | --- | --- |
| `0.1.0` | All five original production packages | Published |
| `0.1.1` | All five original production packages | Published |
| `0.2.0` | All five original production packages | Published |
| `0.2.1` | All six production packages | Published |
| `0.3.0` | Seven production packages, including `Laranet.AspNetCore.Validation` | Published |
| `0.3.1` | Seven production packages, including CRUD introspection | Published |
| `0.4.0` | Ten production packages, including Admin packages | Published |
| `0.4.4` | Seven production packages, including CLI improvements | Published |
| `0.4.5` | Seven production packages, including standalone Admin authentication | Published |
| `0.4.6` | Ten production packages, including declarative Admin registration | Published |
| `0.4.7` | Eleven production packages, including `Laranet.Web` | Published |
| `0.4.8` | Eleven production packages with the full CLI and framework template | Published |
| `0.4.9` | Framework template with Tailwind CSS, Docker Compose, and generator profiles | Published |
| `0.4.10` | Vanilla CSS/JS web root, multi-DbContext support, and `--context` migrations | Published |
| `0.4.11` | Interactive project wizard, convention-based DI, optional HTTP envelopes, Identity permissions | Published |
| `0.4.12` | Idempotent `install:admin`, `install:permission` DbContext patch, `doctor` diagnostics | Published |
| `0.4.13` | Branded Razor UI, cookie-based web auth, reusable components, `make:component` | Published |
| `0.4.15` | Optional multi-tenancy (`install:multitenancy`), Admin/Identity key fixes | Published (current) |
| `0.4.14` | Editable Users/Roles/Permissions CRUD, user role assignment, sidebar shell, `Laranet.Mail` | Published |

`Laranet.Http` was introduced in `0.2.1`. Within a version line, patch releases are
backward compatible and keep package versions synchronized.

## 6. .NET Release Evaluation

When a new .NET version becomes available, Laranet will evaluate whether to support it.

The evaluation should consider:

- Framework compatibility.
- Dependency availability.
- Integration compatibility.
- Required code changes.
- Build and test results.
- Maintenance effort.

Multi-targeting may be introduced when there is a concrete need and the project can maintain reliable testing across all supported targets.

Supporting a new .NET version should not require unnecessary rewrites of existing functionality.

## 7. Support window and end of support

A version line receives fixes only while it is inside its window.

| Line | Bug fixes | Security fixes | Window |
| --- | --- | --- | --- |
| Latest minor of the latest major | Yes | Yes | Until the next minor ships |
| Previous minor of the latest major | Yes | Yes | 6 months after the next minor ships |
| Older minors and every older major | No | No | Ended |
| Pre-1.0 (`0.x`) | No | No | Ends when `1.0.0` ships |

Example, given `1.0.0` followed by `1.1.0`:

- `1.1.x` receives fixes from the day `1.1.0` ships.
- `1.0.x` receives fixes for six months after `1.1.0`, then stops.
- `0.4.x` stops receiving fixes when `1.0.0` ships. The migration path from `0.x`
  is documented in the [migration guide](migration-guide.md), and `1.x` is the
  supported line from then on.

A window ending is announced in the changelog at least 30 days before it takes
effect, so an application has time to move.

The `0.x` line is pre-`1.0`: SemVer does not promise API stability before `1.0.0`,
and maintaining two lines at once is not something this project can do reliably.
`1.0.0` exists precisely so that the supported line stops moving under its users.

A .NET target framework stops being supported no earlier than Microsoft's own
end-of-support date for it. Removal from the supported matrix follows the criteria
below.

- It reaches the end of its official support lifecycle.
- Its dependencies are no longer maintained.
- Maintaining compatibility introduces unreasonable complexity.
- Security or compatibility requirements make continued support impractical.

Such changes should be communicated through release notes and migration documentation.

## 8. Support Channels

Users should report compatibility problems through GitHub Issues.

Reports should include:

- Laranet package version.
- .NET target framework.
- SDK version when relevant.
- Integration package versions.
- Operating system when relevant.
- Error messages or reproduction steps.

Feature requests and compatibility questions should follow the repository's contribution guidelines.

## 9. Policy Evolution

This policy may change as Laranet evolves.

Changes affecting supported frameworks or compatibility guarantees should be documented in the changelog and, when architecturally significant, through an Architecture Decision Record.

## 10. Summary

Laranet prioritizes reliable compatibility over supporting every available .NET version immediately.

**A framework version is supported when Laranet can build, test, and maintain it reliably.**
