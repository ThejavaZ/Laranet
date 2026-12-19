# {{ProjectName}}

Project generated with [Laranet](https://github.com/TheJavaZ/Laranet).

## Configuration

Secrets are never committed. Set them with user-secrets in development:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database={{RootNamespace}};User Id=sa;Password=<password>;TrustServerCertificate=True;Encrypt=True"
dotnet user-secrets set "Auth:Secret" "<at least 32 characters>"
dotnet user-secrets set "Seed:AdminPassword" "<administrator password>"
```

In other environments use the `ConnectionStrings__DefaultConnection`,
`Auth__Secret`, and `Seed__AdminPassword` environment variables.

## Database

The EF CLI is pinned locally so it matches EF Core:

```bash
dotnet tool restore
dotnet ef database update
```

The repository includes a `Dockerfile` and a `.github/workflows/ci.yml` build
workflow. Set the connection string and secrets as environment variables in the
runtime you deploy to.

`InitialCreate` lives in `Database/Migrations`. Treat an applied migration as
immutable: create a new one instead of removing it. Whenever you add a migration,
pass the output directory or EF writes to `Migrations/`:

```bash
dotnet ef migrations add <Name> --output-dir Database/Migrations
```

You can also let the app migrate and seed on startup by setting
`Database:ApplyMigrationsOnStartup` and `Database:SeedOnStartup` to `true`.

## Run

```bash
dotnet run
```

- `GET /health` — health check.
- `/scalar/v1` — API reference in Development.
- `POST /api/Auth/register` and `POST /api/Auth/login` — Identity-backed auth returning a JWT.
- `GET /api/User` with `Authorization: Bearer <token>` — the example protected resource.

## Structure

- `Config/` — one registration method per concern; `Program.cs` stays an index.
- `App/` — HTTP layer, middleware, and the example (stub) domain services.
- `Common/` — entity and paging base types. Replace or extend them for your domain.
- `Database/` — `AppDbContext`, configurations, design-time factory, seeders, migrations.
- `Routes/` — endpoint registration split between API and web.

Files marked `STUB — replace` are examples meant to be replaced by your domain.
