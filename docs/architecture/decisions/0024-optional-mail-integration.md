# ADR-0024: Provide an Optional Mail Integration and `make:mail` / `install:mail`

- **Status:** Accepted
- **Date:** 2026-12-26
- **Related:** [ADR-0002](0002-optional-integrations.md),
  [ADR-0005](0005-intentionally-empty-core.md),
  [ADR-0006](0006-toolkit-with-framework-tooling.md),
  [ADR-0019](0019-laravel-style-route-facade.md),
  [ADR-0023](0023-idempotent-cli-install-commands.md),
  [Ecosystem](../../architecture/ecosystem.md)

## Context and Problem Statement

The flagship template already ships `docker-compose.yml` with Mailpit (SMTP on
`1025`, Web UI on `8025`), but the generated application has no email configuration,
no `IEmailSender`, and no mail generator. Sending a test email today requires manually
adding a package, writing an SMTP adapter, configuring `Smtp` settings, wiring DI, and
setting `Smtp__Host=mailpit` for the containerized app.

The team wants a Laravel-like DX: `laranet make:mail <Name>` and a simple, injectable
way to send mail, while keeping Laranet idiomatic to .NET and reusing the idempotent
`install:*` infrastructure. `docs/architecture/ecosystem.md` currently lists
`Laranet.Mail` as **Out of scope**; a new ADR is required before introducing it.

In .NET 10, `System.Net.Mail.SmtpClient` is obsolete (`SYSLIB0014`) and warnings are
treated as errors, so a maintained SMTP client is required.

## Decision Drivers

- Keep `Laranet` Core empty (ADR-0005) and every integration optional (ADR-0002,
  ADR-0006).
- No static service locator or `Mail::to(...)` facade that hides DI; native constructor
  injection of `IMailer` instead.
- Zero startup failures for applications that never send email.
- Development defaults that work out of the box with Mailpit, both for local `dotnet run`
  and for the `full` Docker Compose profile.
- Generated code remains ordinary, editable C# (ADR-0004) with no hidden runtime
  dependency on `Laranet.Cli`.
- Idempotent, shared installer infrastructure (DRY) with clear single responsibilities
  (SOLID) as the `install:*` command family grows.
- Minimal, justified dependencies: no MailKit alternative needed, no HTML rendering
  package needed.

## Considered Options

- **Add `System.Net.Mail.SmtpClient` to a helper.** Rejected: obsolete in .NET 10,
  fails the build under warnings-as-errors.
- **Generate an SMTP sender directly into each project (no new package).** Avoids a
  new package, but duplicates MailKit adapter code across applications and diverges
  from the modular integration pattern used by `Laranet.Data` / `Laranet.Permission`.
- **Use Mailpit's HTTP API for sending.** Rejected: dev-server specific, not a
  production-capable SMTP path.
- **New optional `Laranet.Mail` package over MailKit, with `make:mail` and
  `install:mail`.** Chosen.

## Decision Outcome

Chosen option: **a new optional `Laranet.Mail` package**, an ADR amendment to
`docs/architecture/ecosystem.md` for mail only, and two CLI commands.

### Package `Laranet.Mail`

- Target: `net10.0`; dependency: `MailKit`; framework reference:
  `Microsoft.AspNetCore.App` (Razor rendering for v2). No dependency on `Laranet`,
  `Laranet.Data`, `Laranet.AspNetCore`, or EF Core.
- Public API (all with XML documentation):
  - `IMailable`: `Subject`, `To` (or recipient collection), `TextBody`, optional
    `HtmlBody`, plus optional `ViewName` and `ViewModel` for Razor views.
  - `IMailer`: `Task SendAsync(IMailable mailable, CancellationToken cancellationToken = default)`

  - `MailOptions` (`Host`, `Port`, `From`, `UseSsl`, optional `Username`/`Password`),
    bound from the `Smtp` configuration section.
  - `AddLaranetMail(this IServiceCollection, IConfiguration?, Action<MailOptions>?)`
    registers `IMailer` with add-if-absent semantics (`TryAddSingleton`/`TryAddScoped`
    as appropriate for thread safety) and `IConfigureOptions<MailOptions>`.
- Sending uses `MailKit.Net.Smtp.SmtpClient`; connection failures throw native SMTP
  exceptions with actionable messages (no custom `Result<T>` or exception hierarchy).
- Missing/invalid SMTP configuration fails **only when sending**, never at host startup.

### CLI `make:mail <Name>`

- `GeneratorKind.Mail`, `MailGenerator`, `Templates/Generators/mail.tpl` and
  `mailview.tpl`, registered in `GeneratorRegistry` and `TemplateCatalog`.
- `--fields "Name:string,Link:string"` produces a typed, editable `IMailable` record in
  `App/Mail/<Name>Mail.cs` (`Mail/<Name>Mail.cs` in plain projects) with `Subject`,
  `TextBody`, and `HtmlBody`.
- `--view` additionally generates `Views/Mail/<Name>.cshtml` (plain Razor, no layout)
  and wires the mailable to render it (v2, see implementation phases).
- Example usage after generation:

  ```csharp
  public sealed class WelcomeController(IMailer mailer) : ControllerBase
  {
      public async Task<IActionResult> Send(CancellationToken ct)
      {
          await mailer.SendAsync(new WelcomeMail("user@example.com", "Javier", "/welcome"), ct);
          return Ok();
      }
  }
  ```

### CLI `install:mail`

Idempotent, reusing shared installer infrastructure:

1. Adds `PackageReference Include="Laranet.Mail" Version="<LaranetVersion.Current>"`
   once via `PackageInstaller`.
2. Generates `Config/MailConfig.cs` exposing `AddMailConfiguration()` (one line in
   `Program.cs`), following ADR-0023's additive-file rule.
3. Patches `appsettings.json` with the `Smtp` section (Mailpit defaults:
   `Host: "localhost"`, `Port: 1025`, `From: "no-reply@<Namespace>.local"`) only when
   absent, preserving user values.
4. Patches `docker-compose.yml` to set `Smtp__Host: mailpit` on the `app` service when
   absent, so the containerized app reaches Mailpit.
5. Generates `docs/MAIL.md` with usage and the Mailpit UI URL (`http://localhost:8025`).
6. Honours `--dry-run`, `--force`, and the generation manifest; never sends mail, never
   starts containers, never runs migrations.

### `make:enum <Name>` (no new runtime package)

Simple generator only: `GeneratorKind.Enum`, `EnumGenerator`,
`Templates/Generators/enum.tpl`, `["Enums"] = ["App", "Enums"]` in
`GeneratorSupport.LaranetFolders`. Supports `--values "Pending,Paid,Shipped"`,
`--type int|string|byte|long` (default `int`), and `--flags`. No domain abstraction or
package is introduced, so no ADR is required.

### DRY / SOLID refactor of `install:*`

As `install:permission`, `install:admin`, and `install:mail` share the same steps,
extract a small internal `InstallerSupport` in `Laranet.Cli` with single
responsibilities:

- project resolution and `.NET 10` / Identity / provider validation,
- idempotent package insertion (`PackageInstaller`),
- primary DbContext resolution (`ProjectContextResolver`),
- idempotent structured patches for `appsettings.json` and `docker-compose.yml`,
- additive file writing via `GenerationWriter` + `GenerationManifest`,
- consistent next-step output via `CliStyle`.

Each `install:*` runner then only declares its own files, packages, and config keys.
This avoids copy-pasted installation logic while keeping the commands independently
testable.

### Not part of this decision

- Changing `Laranet` Core or adding a `Result<T>` / custom exception hierarchy.
- Mandatory mail in `laranet new`: Mailpit remains an optional Compose dependency and
  `Laranet.Mail` is never referenced by default.
- Replacing ASP.NET Core Identity's email confirmation / password reset plumbing.
- Sending real production email during CLI verification (tests use an SMTP stub).

## Consequences

### Positive

- Laravel-like DX (`make:mail`, `make:enum`, `install:mail`) on top of native DI and
  MailKit, with Mailpit working out of the box.
- One maintainable integration package instead of duplicated SMTP code per app.
- Shared installer infrastructure reduces duplication across the `install:*` family.

### Negative

- One more optional package to version, pack, document, and validate, plus a new
  runtime dependency (`MailKit`) scoped to that package only.
- Razor view rendering outside an HTTP request (v2) requires a minimal `HttpContext`
  and creates a fresh DI scope per render; there is no real HTTP request.
- `docs/architecture/ecosystem.md`'s "Out of scope" entry for `Laranet.Mail` is
  narrowed to mail only; authentication/Authorization remain out of scope.

## Implementation phases

1. **Phase 1 (IMPLEMENTED):** ADR acceptance, `Laranet.Mail` v1 (`IMailable`,
   `IMailer`, `MailOptions`, `AddLaranetMail`), `make:mail` without views, `make:enum`,
   and shared `InstallerSupport` refactor.
2. **Phase 2 (IMPLEMENTED):** `install:mail` (packages, `MailConfig.cs`,
   `appsettings.json` and `docker-compose.yml` patches, `docs/MAIL.md`).
3. **Phase 3 (IMPLEMENTED):** `--view` support (Razor `Views/Mail/*.cshtml` rendering via
   native `IRazorViewEngine` and `IMailViewRenderer`), docs, tests, and full verification.

## Confirmation

- Unit tests for `IMailer` against a local SMTP stub (subject, recipients, body,
  missing configuration failure semantics).
- CLI tests for `make:enum` and `make:mail` (layouts, `--fields`, `--view`,
  no unresolved tokens), and for `install:mail` idempotency (`--dry-run`, `--force`,
  appsettings/compose preservation).
- Full suite, `dotnet format --verify-no-changes`, `verify-templates.sh`,
  `verify-generators.sh`, `verify-crud-profiles.sh`, and `verify-packages.sh`.
