# {{ProjectName}}

Generated with [Laranet](https://github.com/TheJavaZ/Laranet) {{LaranetVersion}}.
Database provider: `{{DatabaseProviderName}}`.

## Layout

- `Program.cs` — an index of registrations; add one concern per file in `Config/`.
- `Config/` — `Add*Configuration` / `Use*Configuration` extension methods composed in `Program.cs`.
- `App/` — controllers, requests, validators, services, contracts, middleware, and the example domain.
- `Common/` — entity and paging base types (`PagedQuery`).
- `Database/` — `AppDbContext`, entity configurations, design-time factory, seeders, migrations.
- `Routes/` — `Api.cs` and `Web.cs` endpoint maps.
- `wwwroot/` — static assets served by ASP.NET Core, including the compiled `/css/app.css`.
- `Storage/` — uploads and logs; outside the web root and never served as static files.
- `Styles/app.css` — Tailwind CSS v4 entry compiled by MSBuild before C#.

## Commands

```bash
dotnet build                       # compiles /css/app.css incrementally, then C#
scripts/tailwind.sh --watch        # watch CSS (scripts/tailwind.ps1 --watch on Windows)
dotnet tool restore                # pins the EF CLI locally
dotnet ef database update          # applies migrations
docker compose up                  # default dependencies only
docker compose --profile full up --build  # include the application container
```

## Conventions

- Keep controllers thin: HTTP in `App/Http`, rules in `App/Services`, queries in `Laranet.Data`
  extensions over `IQueryable` (preserve provider translation; do not materialize early).
- Use ASP.NET Core Identity for credentials. Never store passwords or tokens on domain entities.
- Secrets live in `.env` (Docker Compose) or user-secrets (`dotnet run`); never commit them.
- Serve uploads through an authorized endpoint that resolves paths via `UploadConfig`; never map
  `Storage/` as a static root.
- Files marked `STUB — replace` are examples meant to be replaced by your domain.
