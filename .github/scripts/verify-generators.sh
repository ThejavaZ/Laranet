#!/usr/bin/env bash
set -euo pipefail

# Generates every code-producing CLI command into a temporary project and builds the
# result, so a generator that emits non-compiling code fails CI instead of the user.

repository_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
work_directory="$(mktemp -d)"
trap 'rm -rf "$work_directory"' EXIT

dotnet build "$repository_root/src/Laranet.Cli/Laranet.Cli.csproj" \
  --configuration Release \
  --nologo

cli="$repository_root/src/Laranet.Cli/bin/Release/net10.0/Laranet.Cli.dll"

efcore_version="$(
  sed -n \
    's/.*<PackageVersion Include="Microsoft.EntityFrameworkCore.Sqlite" Version="\([^"]*\)".*/\1/p' \
    "$repository_root/Directory.Packages.props"
)"

if [[ -z "$efcore_version" ]]; then
  echo "Could not determine the Microsoft.EntityFrameworkCore.Sqlite version." >&2
  exit 1
fi

fluentvalidation_version="$(
  sed -n \
    's/.*<PackageVersion Include="FluentValidation" Version="\([^"]*\)".*/\1/p' \
    "$repository_root/Directory.Packages.props"
)"

if [[ -z "$fluentvalidation_version" ]]; then
  echo "Could not determine the FluentValidation version." >&2
  exit 1
fi

create_project() {
  local directory="$1"

  mkdir -p "$directory"

  cat > "$directory/App.csproj" <<'EOF'
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="__EFCORE_VERSION__" />
    <PackageReference Include="FluentValidation" Version="__FLUENTVALIDATION_VERSION__" />
  </ItemGroup>
</Project>
EOF

  sed -i "s/__EFCORE_VERSION__/$efcore_version/" "$directory/App.csproj"
  sed -i "s/__FLUENTVALIDATION_VERSION__/$fluentvalidation_version/" "$directory/App.csproj"

  cat > "$directory/Program.cs" <<'EOF'
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

app.Run();
EOF

  cat > "$directory/AppDbContext.cs" <<'EOF'
using Microsoft.EntityFrameworkCore;

namespace App;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
}
EOF
}

# The admin generators validate that Laranet.Admin.AspNetCore is referenced, which a
# ProjectReference satisfies once the project has been restored.
create_admin_project() {
  local directory="$1"

  create_project "$directory"

  cat > "$directory/App.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Sqlite" Version="$efcore_version" />
    <ProjectReference Include="$repository_root/src/Laranet.Admin.AspNetCore/Laranet.Admin.AspNetCore.csproj" />
    <ProjectReference Include="$repository_root/src/Laranet.Admin.EntityFrameworkCore/Laranet.Admin.EntityFrameworkCore.csproj" />
  </ItemGroup>
</Project>
EOF

  cat > "$directory/Program.cs" <<'EOF'
using Laranet.Admin.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddLaranetAdmin();

var app = builder.Build();

app.MapControllers();
app.MapRazorPages();

app.Run();
EOF

  dotnet restore "$directory/App.csproj" --nologo
}

generate() {
  local directory="$1"
  shift

  echo "::group::laranet $*"
  dotnet "$cli" "$@" --output "$directory"
  echo "::endgroup::"
}

build() {
  local directory="$1"
  local label="$2"

  echo "::group::Building $label"
  dotnet build "$directory/App.csproj" \
    --configuration Release \
    --nologo \
    --warnaserror
  echo "::endgroup::"
}

# Diagnostics must not crash. Findings exit 1, failures exit 2 or higher.
diagnose() {
  local label="$1"
  shift

  echo "::group::Running $label"
  set +e
  dotnet "$cli" "$@"
  local code=$?
  set -e

  if (( code > 1 )); then
    echo "$label failed with exit code $code." >&2
    exit 1
  fi
  echo "::endgroup::"
}

# --- Plain generators ---------------------------------------------------------

basic="$work_directory/basic"
create_project "$basic"
generate "$basic" make:model Widget
generate "$basic" make:service Widget
generate "$basic" make:controller Widget
generate "$basic" make:middleware Widget
generate "$basic" make:repository Widget
generate "$basic" make:config WidgetOptions
build "$basic" "model, service, controller, middleware, repository, config"

# --- Web generators -----------------------------------------------------------

web="$work_directory/web"
create_project "$web"
generate "$web" make:page Products/Index
generate "$web" make:view Shared/Empty
generate "$web" make:request StoreProduct \
  --fields "Name:string,Email:string,Price:decimal"
build "$web" "make:page, make:view, make:request"

diagnose "route:list" route:list --path "$web"

# --- API resource, introspected from the generated model ----------------------

resource="$work_directory/resource"
create_project "$resource"
generate "$resource" make:model Widget
generate "$resource" make:resource Widget
build "$resource" "make:resource"

# --- Composite and CRUD generators -------------------------------------------

all="$work_directory/all"
create_project "$all"
generate "$all" make:all Product
build "$all" "make:all"

crud="$work_directory/crud"
create_project "$crud"
generate "$crud" make:crud Product \
  --profile standard \
  --fields "Name:string,Price:decimal,Description:string?,Stock:int"
build "$crud" "make:crud"

# --- CQRS generators ----------------------------------------------------------

cqrs="$work_directory/cqrs"
create_project "$cqrs"
generate "$cqrs" make:command CreateWidget --with-handler
generate "$cqrs" make:query GetWidget --with-handler
generate "$cqrs" make:handler GetWidgetQuery
build "$cqrs" "make:command, make:query, make:handler"

# --- DbContext and configuration ---------------------------------------------

database="$work_directory/database"
create_project "$database"
generate "$database" make:model Widget
generate "$database" make:dbcontext StoreContext --provider sqlite --entities Widget
build "$database" "make:dbcontext"

# --- Admin generators ---------------------------------------------------------

admin="$work_directory/admin"
create_admin_project "$admin"
generate "$admin" make:model Widget
generate "$admin" admin:resource Widget
generate "$admin" admin:user
generate "$admin" admin:install
build "$admin" "admin:resource, admin:user, admin:install"

diagnose "admin:check" admin:check --path "$admin"
diagnose "doctor" doctor --path "$admin"
diagnose "list" list

echo "All generated code built successfully."
