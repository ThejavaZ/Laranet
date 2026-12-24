# Development stack for {{ProjectName}}.
#
# `docker compose up` starts only the default dependencies ({{ComposeDefaultDependencies}}).
# The application is opt-in:
#
#   docker compose --profile full up --build
#   docker compose --profile cache up -d   # optional Redis
#
# Variables come from .env (copy .env.example first); .env is ignored by git.
{{ComposeDbHostNote}}

services:
  mailpit:
    image: axllent/mailpit:v1.35.0
    restart: unless-stopped
    ports:
      - "1025:1025" # SMTP
      - "8025:8025" # Web UI
    volumes:
      - mailpit-data:/data
    healthcheck:
      test: ["CMD", "/mailpit", "readyz"]
      interval: 5s
      timeout: 3s
      retries: 12

{{ComposeDatabaseService}}
  redis:
    image: redis:8.2-alpine
    profiles: ["cache"]
    restart: unless-stopped
    ports:
      - "6379:6379"
    volumes:
      - redis-data:/data
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 5s
      timeout: 3s
      retries: 10

  app:
    profiles: ["full"]
    build:
      context: .
      dockerfile: Dockerfile
    env_file:
      - .env
    restart: unless-stopped
    ports:
      - "8080:8080"
    environment:
      ASPNETCORE_URLS: http://+:8080
{{ComposeAppEnvironment}}    depends_on:
      mailpit:
        condition: service_healthy
{{ComposeDatabaseDependsOn}}
volumes:
  mailpit-data:
{{ComposeDatabaseVolumes}}  redis-data:
