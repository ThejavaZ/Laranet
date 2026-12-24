# Environment values shared by the local stack and the application container.
# Copy .env.example to .env before running docker compose. .env is ignored by git.
# Secrets here are for LOCAL DEVELOPMENT ONLY; never commit them or reuse them in production.
# When running `dotnet run` outside Docker, use `dotnet user-secrets` instead.

APP_NAME={{RootNamespace}}
ASPNETCORE_URLS=http://+:8080

{{ComposeDbHostNote}}
DB_HOST=localhost
{{ComposeEnvDatabaseVariables}}ConnectionStrings__DefaultConnection={{ComposeLocalConnectionString}}

Auth__Issuer={{RootNamespace}}
Auth__Audience={{RootNamespace}}.Client
Auth__Secret={{ComposeAuthSecret}}
Seed__AdminEmail=admin@localhost
Seed__AdminPassword={{ComposeAdminPassword}}
SMTP_HOST=localhost
SMTP_PORT=1025
REDIS_URL=localhost:6379
