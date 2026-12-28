# CLI Command Map

This document maps every command exposed by `Laranet.Cli`, the files it generates, its
flags, and the overlaps that were resolved during the CLI audit.

## Commands

| Command | Generates | Main flags |
| --- | --- | --- |
| `new` | A project from a template. | `--template`, `--layout`, `--sln`, `--with`, `--output`, `--namespace` |
| `make:model` | `Models/<Name>.cs` | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:entity` | `Entities/<Name>.cs` | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:service` | `Services/<Name>Service.cs` | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i`, `--interface` |
| `make:controller` | `Controllers/<Name>Controller.cs` | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i`, `--profile` |
| `make:middleware` | `Middleware/<Name>Middleware.cs` | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:all` | `Models/`, `Services/`, `Controllers/` together. | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:resource` | `Contracts/<Name>Resource.cs` (API view model). | `-o`, `-n`, `--fields`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:crud` | Entity, DTOs, controller, and optional service/repository. | `-p`, `-c`, `--fields`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i`, `--from-model`, `--scaffold` |
| `make:repository` | `Repositories/<Name>Repository.cs` scaffold. | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:command` | `Commands/<Name>Command.cs` and optional handler. | `--mediator`, `--profile`, `--with-handler`, `--with-tests`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:query` | `Queries/<Name>Query.cs` and optional handler; `--list` writes the HTTP `App/Http/Queries/<Name>Query.cs` instead. | `--mediator`, `--profile`, `--with-handler`, `--with-tests`, `--list`, `--fields`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:handler` | `Handlers/<Name>Handler.cs`. | `--profile`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:dbcontext` | `DbContexts/`, `Configurations/<Context>/`, `Factories/`, and an additive `Config/<Context>DatabaseConfig.cs`; adds the EF provider package when missing. | `--provider`, `--entities`, `--connection`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:config` | `Configuration/<Name>Options.cs` and registration. | `--section`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:enum` | `App/Enums/<Name>.cs` (or `Enums/` in plain projects). | `--values`, `--type`, `--flags`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:mail` | `App/Mail/<Name>Mail.cs` (`IMailable`); with `--view`, `Views/Mail/<Name>.cshtml`. | `--fields`, `--view`, `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:component` | `Views/Shared/Components/_<Name>.cshtml` reusable Razor partial. | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `make:migration <name>` | Adds a migration under `Database/Migrations` (or `Database/Migrations/<Context>`). | `-p`, `--context` |
| `migrate` | Applies pending migrations. | `-p`, `--context` |
| `migrate:fresh` | Drops and reapplies migrations. | `-p`, `--context`, `--seed` |
| `install:permission` | Adds `Laranet.Permission`, patches the Identity DbContext, and generates config/docs idempotently; `--endpoints` generates the editable roles/permissions CRUD stack (API + web + services + repository + requests + validators + views). | `-o`, `-n`, `-f`, `--dry-run`, `--migration`, `--endpoints` |
| `install:admin` | Adds the Admin packages and generates the optional Admin integration idempotently. | `-o`, `-n`, `-f`, `--dry-run`, `--auth`, `--migration` |
| `install:mail` | Adds `Laranet.Mail`, `Config/MailConfig.cs`, Mailpit `Smtp` settings, and `Smtp__Host=mailpit` in Compose. | `-o`, `-n`, `-f`, `--dry-run` |
| `doctor` | No files. Diagnostics only. | `--path`, `--json`, `--strict`, `--check-pagination`, `--check-controller-dbcontext`, `--check-dto-entities` |
| `route:list` | No files. Lists discovered routes in the target application. | `--path`, `--json` |
| `admin:install` | `Admin/README.md` installation guide. | `-o`, `-n`, `-f`, `--dry-run` |
| `admin:resource` | `Admin/Resources/<Name>Resource.cs`. | `-o`, `-n`, `--fields`, `--policy`, `-f`, `--dry-run`, `--flat`, `-i` |
| `admin:user` | `Seeders/<Name>Seeder.cs`. | `-o`, `-n`, `-f`, `--dry-run`, `--flat`, `-i` |
| `admin:check` | No files. Validates admin installation. | `--path`, `--json` |
| `list` | No files. Command catalog. | none |

## Resolved overlaps

| Overlap | Resolution |
| --- | --- |
| `make:resource` (old) generated model, service, and controller, overlapping with `make:crud`. | Renamed to `make:all`. `make:resource` now generates only an API Resource view model. |
| `make:crud` and `make:all` both generate controllers. | `make:all` is the small scaffold; `make:crud` is the database-backed CRUD surface. |
| `--force` could be mistaken for selecting generation mode. | `--force` only overwrites files. Mode selection uses `--from-model` and `--scaffold`. |
| `--profile` has different accepted values for CRUD and CQRS. | Documented separately; CRUD uses `simple`, `standard`, `clean`, `modular`; CQRS uses `simple`, `standard`, `clean`. |
| `--fields` is only valid for `make:crud` and `make:resource`. | Other generators do not accept it. |
| `make:dbcontext` and `make:crud` both mention entities. | `make:dbcontext` creates the context; `make:crud` uses an existing context. |

## Security findings

| ID | Severity | Finding | Resolution |
| --- | --- | --- | --- |
| CLI-SEC-001 | High | `make:dbcontext` generated a design-time factory with hardcoded connection strings. | The factory now reads `ConnectionStrings__<ContextName>` from the environment and throws a clear error when it is missing. |
| CLI-SEC-002 | Medium | Unknown commands previously relied only on the framework suggestion. | Unknown commands now use a Levenshtein-based suggestion with a clear next step. |
| CLI-SEC-003 | Medium | Generated controllers always used `Remove()` for deletion. | Soft-deletable entities now generate `IsDeleted` and `DeletedAt` updates. |
| CLI-SEC-004 | Low | No tenant boundary is generated by default. | Tenant filtering remains an application responsibility; the generator does not emit shared tenant state. |
| CLI-SEC-005 | Low | Generated files could be overwritten without tracking user edits. | `.laranet/manifest.json` stores SHA-256 hashes per generated file; `GenerationWriter` leaves `Untouched` files alone and protects `Edited`/`Untracked` files unless `--force` or interactive confirmation. |

## Notes

- `about` and `env` are not implemented commands. `route:list` is implemented.
- `install:permission` and `install:admin` are published in `0.4.14` and remain
  idempotent project installers. See
  [ADR-0023](../architecture/decisions/0023-idempotent-cli-install-commands.md).
  `install:auth` and `install:pagination` are out of scope because the flagship template
  already includes Identity/JWT and pagination.
- `laranet new` opens the interactive wizard on a real terminal; use
  `--no-interaction` in scripts and CI, or `--interactive` to force the wizard.
- No secrets or credentials are written to disk or printed by any command.
