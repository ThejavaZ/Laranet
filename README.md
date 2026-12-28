# Laranet

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/laranet-banner-dark-remake.webp">
  <img src="assets/branding/laranet-logo-horizontal-on-white.png" alt="Laranet — Software Framework" width="1200">
</picture>

**A modular .NET application framework built on native conventions.**

Laranet packages stay modular and independently installable. `laranet new` scaffolds a
complete application architecture so a new project compiles, runs, and is ready to
extend. It adds conventions, query utilities, integrations, and code generation on top
of ASP.NET Core, EF Core, and the native .NET lifecycle.

Our goal is simple: make .NET development more productive, expressive, and enjoyable without compromising the principles and strengths of the platform.

> Don't make .NET look like Laravel. Make .NET feel better to work with.

## Philosophy

Laranet is built around a few core principles:

- **Expressiveness:** Write clean, readable, and intuitive code.
- **Productivity:** Reduce boilerplate and repetitive implementations.
- **Simplicity:** Prefer straightforward solutions over unnecessary complexity.
- **Extensibility:** Build abstractions that developers can customize and extend.
- **Native integration:** Embrace the .NET ecosystem rather than reinventing it.
- **Modularity:** Install only the packages an application needs.

Laranet is a **toolkit by packages, a framework by template**. It does not replace
ASP.NET Core, EF Core, dependency injection, or the native .NET lifecycle. It adds
conventions, query utilities, integrations, and code generation on top of them.

## Packages

| Package | Purpose |
| --- | --- |
| `Laranet.Data` | Provider-neutral `IQueryable` search, sorting, filtering, and pagination. |
| `Laranet.EntityFrameworkCore` | Asynchronous EF Core pagination and optional conventions. |
| `Laranet.AspNetCore` | Pagination HTTP headers, Minimal API results, and optional standardized responses. |
| `Laranet.AspNetCore.Validation` | FluentValidation integration for Minimal APIs and MVC controllers. |
| `Laranet.Web` | Laravel-style route facade over native ASP.NET Core endpoint routing. |
| `Laranet.DependencyInjection` | Opt-in convention-based service registration. |
| `Laranet.Permission` | Identity-based roles and permissions with `[Permission]` policies. |
| `Laranet.Mail` | Optional MailKit-based `IMailable`/`IMailer` integration with Mailpit defaults. |
| `Laranet.MultiTenancy` | Optional tenant context, claim/header resolution, and tenant catalog contracts. |
| `Laranet.MultiTenancy.EntityFrameworkCore` | Optional composable EF Core tenant query filters and save-time validation. |
| `Laranet.Cli` | Project creation, code generation, and `install:*` commands. |
| `Laranet.Admin` | Experimental provider-neutral admin contracts. |
| `Laranet.Admin.AspNetCore` | Experimental Razor Pages admin integration. |
| `Laranet.Admin.EntityFrameworkCore` | Experimental EF Core admin data adapter. |
| [`Laranet.Http`](https://www.nuget.org/packages/Laranet.Http/) | Typed, cancellation-aware convenience layer with safe retries over `HttpClient`. |
| `Laranet` | Core package, intentionally empty until a shared abstraction is justified. |

```bash
dotnet add package Laranet.Data
dotnet add package Laranet.EntityFrameworkCore
dotnet add package Laranet.AspNetCore
dotnet add package Laranet.AspNetCore.Validation
dotnet add package Laranet.Web
dotnet tool install --global Laranet.Cli
```

The fastest path is `laranet new MyApp`: it creates the full architecture with the
packages you need already referenced, including the optional ones selected with
`--with`.

## Documentation

- [Documentation index](docs/README.md)
- [Admin prototype](samples/Laranet.Samples.Admin/README.md)
- [Installation](docs/getting-started/installation.md)
- [Quick start](docs/getting-started/quick-start.md)
- [Core concepts](docs/concepts/core-concepts.md)
- [API reference](docs/api/README.md)
- [Package overview](docs/packages/README.md)
- [Branding](docs/branding.md)

## Samples

- [Console sample](samples/Laranet.Samples.Console)
- [Web API sample](samples/Laranet.Samples.WebApi)

## Contributing

- [Contributing guidelines](CONTRIBUTING.md)
- [Code of Conduct](CODE_OF_CONDUCT.md)
- [Development workflow](docs/development/development-workflow.md)
- [Testing guidelines](docs/development/testing-guidelines.md)
- [Security policy](SECURITY.md)

## Roadmap

- [Project roadmap](docs/roadmap/README.md)
- [Version 1](docs/roadmap/v1.md)
- [Version 2](docs/roadmap/v2.md)
- [Version 3](docs/roadmap/v3.md)
- [Version 4](docs/roadmap/v4.md)
- [Version 5 — `1.0.0`](docs/roadmap/v5.md)
- [Version 6](docs/roadmap/v6.md)

## License

Laranet is licensed under the [MIT License](LICENSE).
