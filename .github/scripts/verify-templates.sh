#!/usr/bin/env bash
set -euo pipefail

repository_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
work_directory="$(mktemp -d)"
trap 'rm -rf "$work_directory"' EXIT

dotnet build "$repository_root/src/Laranet.Cli/Laranet.Cli.csproj" \
  --configuration Release \
  --nologo

cli="$repository_root/src/Laranet.Cli/bin/Release/net10.0/Laranet.Cli.dll"

# The laranet template references the Laranet packages. Pack the current source
# into a temporary feed and restore the generated project into a fresh packages
# folder so this verifies the code in the repository, not whatever version is
# already cached or published.
feed_directory="$work_directory/feed"
packages_directory="$work_directory/packages"
mkdir -p "$feed_directory"

for project in \
  Laranet \
  Laranet.Data \
  Laranet.EntityFrameworkCore \
  Laranet.AspNetCore \
  Laranet.AspNetCore.Validation \
  Laranet.DependencyInjection \
  Laranet.Admin \
  Laranet.Admin.AspNetCore \
  Laranet.Admin.EntityFrameworkCore \
  Laranet.Http \
  Laranet.Mail \
  Laranet.MultiTenancy \
  Laranet.MultiTenancy.EntityFrameworkCore \
  Laranet.Permission \
  Laranet.Web; do
  dotnet pack "$repository_root/src/$project/$project.csproj" \
    --configuration Release \
    --output "$feed_directory" \
    --nologo >/dev/null
done

cat > "$work_directory/NuGet.config" <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
    <add key="laranet-local" value="$feed_directory" />
  </packageSources>
</configuration>
EOF

templates=(
  minimal-api
  mvc
  layered
  hexagonal
  modular
  console
)

for template in "${templates[@]}"; do
  name="verify-${template}"

  echo "::group::Building $template template"

  dotnet "$cli" new "$name" \
    --template "$template" \
    --layout repository \
    --output "$work_directory"

  NUGET_PACKAGES="$packages_directory" \
    dotnet build "$work_directory/$name/$name.slnx" \
      --configuration Release \
      --nologo

  echo "::endgroup::"
done

for database in sqlite sqlserver postgres mysql mariadb; do
  name="verify-laranet-${database}"

  echo "::group::Building laranet template ($database)"

  dotnet "$cli" new "$name" \
    --template laranet \
    --database "$database" \
    --layout repository \
    --output "$work_directory"

  NUGET_PACKAGES="$packages_directory" \
    dotnet build "$work_directory/$name/$name.slnx" \
      --configuration Release \
      --nologo

  echo "::endgroup::"
done
