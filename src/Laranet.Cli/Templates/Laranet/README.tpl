# {{ProjectName}}

Project generated with [Laranet](https://github.com/TheJavaZ/Laranet) {{LaranetVersion}}.
Database provider: `{{DatabaseProviderName}}`.

## Configuration

Secrets are never committed. Set them with user-secrets in development:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "{{ConnectionStringExample}}"
dotnet user-secrets set "Auth:Secret" "<at least 32 characters>"
dotnet user-secrets set "Seed:AdminPassword" "<administrator password>"
```

In other environments use the `ConnectionStrings__DefaultConnection`,
`Auth__Secret`, and `Seed__AdminPassword` environment variables.

## Run

```bash
dotnet build
dotnet run
```

`dotnet build` compiles Tailwind CSS v4 first into `wwwroot/css/app.css` (incremental,
single standalone binary, no Node.js/npm/Vite). To iterate on styles:

```bash
scripts/tailwind.sh --watch        # Windows: scripts/tailwind.ps1 --watch
```

The CLI binary is pinned to `v4.3.5`, checksum-verified, and cached in
`~/.laranet/tools` (override with `LARANET_TAILWIND_DIR`). Nothing in `.laranet/` is
committed. Set `LaranetTailwindSkip=true` to skip CSS compilation when needed.

- `GET /` — welcome page rendered with the compiled Tailwind stylesheet.
- `GET /health` — health check.
- `/scalar/v1` — API reference in Development.
- `POST /api/Auth/register` and `POST /api/Auth/login` — Identity-backed auth returning a JWT.
- `GET /api/User` with `Authorization: Bearer <token>` — example protected resource with
  `?page=&pageSize=&search=&sortBy=&sortDescending=`, `PagedResult<T>`, and pagination headers.
- `GET /status` — application status.

## Database

The EF CLI is pinned locally so it matches EF Core:

```bash
dotnet tool restore
dotnet ef database update
```

`InitialCreate` lives in `Database/Migrations`. Treat an applied migration as
immutable: create a new one instead of removing it. Whenever you add a migration,
pass the output directory or EF writes to `Migrations/`:

```bash
dotnet ef migrations add <Name> --output-dir Database/Migrations
```

You can also let the app migrate and seed on startup by setting
`Database:ApplyMigrationsOnStartup` and `Database:SeedOnStartup` to `true`.

## Docker Compose

Copy `.env.example` to `.env` first. `.env` holds development-only secrets and is
ignored by git; `.env.example` lists the same variables with placeholders.

```bash
docker compose up                         # default dependencies only (Mailpit + database when applicable)
docker compose --profile full up --build  # include the application on http://localhost:8080
docker compose --profile cache up -d      # optional Redis
```

Mailpit exposes SMTP on `1025` and its web UI on `8025`. `docker compose up` does
not start the application: it lives behind the `full` profile. Each service uses a
named volume and a real healthcheck, and the app waits for its dependencies to be
`service_healthy`.

`DB_HOST=localhost` in `.env` is for the app running on your machine. Inside the
application container, `docker-compose.yml` overrides `DB_HOST` with the compose
service name (`db`), and overrides `ConnectionStrings__DefaultConnection` with the
compose connection string. When running `dotnet run` directly, configure the
connection string through user-secrets instead of `.env`.

## Static files and storage

- `wwwroot/` is the native web root: `/css/app.css`, `/favicon.svg`, and any static
  assets you add are served directly by ASP.NET Core.
- `Storage/` is outside the web root (`Storage/uploads`, `Storage/logs`) and ignored
  by git except for `.gitkeep`. Never serve `Storage/` with static-file middleware;
  expose uploads through an authorized endpoint using `UploadConfig.ResolveUploadsPath`.

## Structure

- `Config/` — one registration method per concern; `Program.cs` stays an index.
- `App/` — HTTP layer, middleware, and the example (stub) domain services.
- `Common/` — entity and paging base types. Replace or extend them for your domain.
- `Database/` — `AppDbContext`, configurations, design-time factory, seeders, migrations.
- `Routes/` — endpoint registration split between API and web.
- `Styles/` and `scripts/` — Tailwind CSS entry and pinned standalone CLI build scripts.

Files marked `STUB — replace` are examples meant to be replaced by your domain.
