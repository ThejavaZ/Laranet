#!/usr/bin/env bash
set -euo pipefail

package_dir="${1:-artifacts/packages}"
expected_version="${2:-}"

if [ ! -d "$package_dir" ]; then
  echo "::error::Package directory '$package_dir' does not exist."
  exit 1
fi

mapfile -t packages < <(
  find "$package_dir" -maxdepth 1 \
    \( -name 'Laranet.[0-9]*.nupkg' \
       -o -name 'Laranet.Data.[0-9]*.nupkg' \
       -o -name 'Laranet.EntityFrameworkCore.[0-9]*.nupkg' \
       -o -name 'Laranet.AspNetCore.[0-9]*.nupkg' \
       -o -name 'Laranet.AspNetCore.Validation.[0-9]*.nupkg' \
       -o -name 'Laranet.DependencyInjection.[0-9]*.nupkg' \
       -o -name 'Laranet.Admin.[0-9]*.nupkg' \
       -o -name 'Laranet.Admin.AspNetCore.[0-9]*.nupkg' \
       -o -name 'Laranet.Admin.EntityFrameworkCore.[0-9]*.nupkg' \
       -o -name 'Laranet.Cli.[0-9]*.nupkg' \
       -o -name 'Laranet.Http.[0-9]*.nupkg' \
       -o -name 'Laranet.Mail.[0-9]*.nupkg' \
       -o -name 'Laranet.MultiTenancy.[0-9]*.nupkg' \
       -o -name 'Laranet.MultiTenancy.EntityFrameworkCore.[0-9]*.nupkg' \
       -o -name 'Laranet.Permission.[0-9]*.nupkg' \
       -o -name 'Laranet.Web.[0-9]*.nupkg' \) \
    | sort
)

if [ "${#packages[@]}" -ne 16 ]; then
  echo "::error::Expected exactly sixteen production packages, found ${#packages[@]}."
  exit 1
fi

core_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.[0-9]*.nupkg')"
data_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Data.[0-9]*.nupkg')"
ef_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.EntityFrameworkCore.[0-9]*.nupkg')"
aspnet_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.AspNetCore.[0-9]*.nupkg')"
validation_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.AspNetCore.Validation.[0-9]*.nupkg')"
di_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.DependencyInjection.[0-9]*.nupkg')"
cli_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Cli.[0-9]*.nupkg')"
http_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Http.[0-9]*.nupkg')"
mail_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Mail.[0-9]*.nupkg')"
multitenancy_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.MultiTenancy.[0-9]*.nupkg')"
multitenancy_ef_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.MultiTenancy.EntityFrameworkCore.[0-9]*.nupkg')"
permission_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Permission.[0-9]*.nupkg')"
web_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Web.[0-9]*.nupkg')"
admin_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Admin.[0-9]*.nupkg')"
admin_aspnet_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Admin.AspNetCore.[0-9]*.nupkg')"
admin_ef_package="$(find "$package_dir" -maxdepth 1 -name 'Laranet.Admin.EntityFrameworkCore.[0-9]*.nupkg')"

core_nuspec="$(unzip -p "$core_package" '*.nuspec')"
data_nuspec="$(unzip -p "$data_package" '*.nuspec')"
ef_nuspec="$(unzip -p "$ef_package" '*.nuspec')"
aspnet_nuspec="$(unzip -p "$aspnet_package" '*.nuspec')"
validation_nuspec="$(unzip -p "$validation_package" '*.nuspec')"
di_nuspec="$(unzip -p "$di_package" '*.nuspec')"
cli_nuspec="$(unzip -p "$cli_package" '*.nuspec')"
http_nuspec="$(unzip -p "$http_package" '*.nuspec')"
mail_nuspec="$(unzip -p "$mail_package" '*.nuspec')"
multitenancy_nuspec="$(unzip -p "$multitenancy_package" '*.nuspec')"
multitenancy_ef_nuspec="$(unzip -p "$multitenancy_ef_package" '*.nuspec')"
permission_nuspec="$(unzip -p "$permission_package" '*.nuspec')"
web_nuspec="$(unzip -p "$web_package" '*.nuspec')"
admin_nuspec="$(unzip -p "$admin_package" '*.nuspec')"
admin_aspnet_nuspec="$(unzip -p "$admin_aspnet_package" '*.nuspec')"
admin_ef_nuspec="$(unzip -p "$admin_ef_package" '*.nuspec')"

for package in "$core_package" "$data_package"; do
  nuspec="$(unzip -p "$package" '*.nuspec')"

  if grep -Eq 'Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore' <<< "$nuspec"; then
    echo "::error::Forbidden dependency found in $package."
    exit 1
  fi
done

if grep -Eq 'Microsoft\.AspNetCore' <<< "$ef_nuspec"; then
  echo "::error::Forbidden ASP.NET Core dependency found in $ef_package."
  exit 1
fi

if grep -Eq 'Microsoft\.EntityFrameworkCore' <<< "$aspnet_nuspec"; then
  echo "::error::Forbidden EF Core dependency found in $aspnet_package."
  exit 1
fi

if ! grep -q '<frameworkReference name="Microsoft.AspNetCore.App" />' <<< "$aspnet_nuspec"; then
  echo "::error::$aspnet_package must reference the Microsoft.AspNetCore.App framework."
  exit 1
fi

if grep -Eq 'Microsoft\.EntityFrameworkCore' <<< "$validation_nuspec"; then
  echo "::error::Forbidden EF Core dependency found in $validation_package."
  exit 1
fi

if ! grep -q '<frameworkReference name="Microsoft.AspNetCore.App" />' <<< "$validation_nuspec"; then
  echo "::error::$validation_package must reference the Microsoft.AspNetCore.App framework."
  exit 1
fi

if ! grep -q '<dependency id="FluentValidation" version="12.2.0"' <<< "$validation_nuspec"; then
  echo "::error::$validation_package must depend on FluentValidation 12.2.0."
  exit 1
fi

if grep -Eq '<dependency id="Laranet' <<< "$validation_nuspec"; then
  echo "::error::$validation_package must not depend on other Laranet packages."
  exit 1
fi

# Admin package must not depend on EF Core or ASP.NET Core
if grep -Eq 'Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore' <<< "$admin_nuspec"; then
  echo "::error::Forbidden dependency found in $admin_package."
  exit 1
fi

# Admin.AspNetCore must reference ASP.NET Core and depend on Laranet.Admin
if ! grep -q '<frameworkReference name="Microsoft.AspNetCore.App" />' <<< "$admin_aspnet_nuspec"; then
  echo "::error::$admin_aspnet_package must reference the Microsoft.AspNetCore.App framework."
  exit 1
fi

if ! grep -q '<dependency id="Laranet.Admin" version=' <<< "$admin_aspnet_nuspec"; then
  echo "::error::$admin_aspnet_package must depend on Laranet.Admin."
  exit 1
fi

# Admin.EntityFrameworkCore must depend on Laranet.Admin and EF Core
if ! grep -q '<dependency id="Laranet.Admin" version=' <<< "$admin_ef_nuspec"; then
  echo "::error::$admin_ef_package must depend on Laranet.Admin."
  exit 1
fi

if ! grep -q '<dependency id="Microsoft.EntityFrameworkCore" version=' <<< "$admin_ef_nuspec"; then
  echo "::error::$admin_ef_package must depend on Microsoft.EntityFrameworkCore."
  exit 1
fi


if grep -Eq 'Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore' <<< "$cli_nuspec"; then
  echo "::error::Forbidden dependency found in $cli_package."
  exit 1
fi

if grep -Eq 'Microsoft\.EntityFrameworkCore|Microsoft\.AspNetCore' <<< "$http_nuspec"; then
  echo "::error::Forbidden dependency found in $http_package."
  exit 1
fi

if ! grep -q '<dependency id="Microsoft.Extensions.Http" version="10.0.14"' <<< "$http_nuspec"; then
  echo "::error::$http_package must depend on Microsoft.Extensions.Http 10.0.14."
  exit 1
fi

if grep -Eq '<dependency id="Laranet(\.Data)?"' <<< "$http_nuspec"; then
  echo "::error::$http_package must not depend on other Laranet packages."
  exit 1
fi

for nuspec in "$core_nuspec" "$data_nuspec" "$ef_nuspec" "$aspnet_nuspec" "$validation_nuspec" "$cli_nuspec"; do
  if grep -q '<dependency id="Laranet.Http"' <<< "$nuspec"; then
    echo "::error::Laranet.Http must remain independently removable."
    exit 1
  fi
done

if ! grep -q '<packageType name="DotnetTool" />' <<< "$cli_nuspec"; then
  echo "::error::$cli_package must be a .NET tool package."
  exit 1
fi

cli_tool_settings="$(unzip -p "$cli_package" 'tools/*/any/DotnetToolSettings.xml')"

if ! grep -q '<Command Name="laranet"' <<< "$cli_tool_settings"; then
  echo "::error::$cli_package must expose the laranet command."
  exit 1
fi

core_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$core_nuspec" | head -n 1)"
multitenancy_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$multitenancy_nuspec" | head -n 1)"
multitenancy_ef_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$multitenancy_ef_nuspec" | head -n 1)"
admin_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$admin_nuspec" | head -n 1)"
admin_aspnet_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$admin_aspnet_nuspec" | head -n 1)"
admin_ef_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$admin_ef_nuspec" | head -n 1)"
data_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$data_nuspec" | head -n 1)"
ef_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$ef_nuspec" | head -n 1)"
aspnet_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$aspnet_nuspec" | head -n 1)"
validation_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$validation_nuspec" | head -n 1)"
cli_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$cli_nuspec" | head -n 1)"
http_version="$(grep -oP '(?<=<version>)[^<]+' <<< "$http_nuspec" | head -n 1)"

if [ -n "$expected_version" ] && [ "$core_version" != "$expected_version" ]; then
  echo "::error::Expected package version '$expected_version', found '$core_version'."
  exit 1
fi

for package in "$ef_package" "$aspnet_package"; do
  nuspec="$(unzip -p "$package" '*.nuspec')"

  if ! grep -q "<dependency id=\"Laranet.Data\" version=\"$data_version\"" <<< "$nuspec"; then
    echo "::error::$package must depend on Laranet.Data $data_version."
    exit 1
  fi
done

if ! grep -q '<dependency id="Microsoft.EntityFrameworkCore" version="10.0.16"' <<< "$ef_nuspec"; then
  echo "::error::$ef_package must depend on Microsoft.EntityFrameworkCore 10.0.16."
  exit 1
fi

if [ "$core_version" != "$data_version" ] \
  || [ "$core_version" != "$ef_version" ] \
  || [ "$core_version" != "$aspnet_version" ] \
  || [ "$core_version" != "$validation_version" ] \
  || [ "$core_version" != "$cli_version" ] \
  || [ "$core_version" != "$http_version" ] \
  || [ "$core_version" != "$admin_version" ] \
  || [ "$core_version" != "$admin_aspnet_version" ] \
  || [ "$core_version" != "$admin_ef_version" ] \
  || [ "$core_version" != "$multitenancy_version" ] \
  || [ "$core_version" != "$multitenancy_ef_version" ]; then
  echo "::error::Package versions are not synchronized: Laranet=$core_version, Laranet.Data=$data_version, Laranet.EntityFrameworkCore=$ef_version, Laranet.AspNetCore=$aspnet_version, Laranet.AspNetCore.Validation=$validation_version, Laranet.Cli=$cli_version, Laranet.Http=$http_version, Laranet.Admin=$admin_version, Laranet.Admin.AspNetCore=$admin_aspnet_version, Laranet.Admin.EntityFrameworkCore=$admin_ef_version, Laranet.MultiTenancy=$multitenancy_version, Laranet.MultiTenancy.EntityFrameworkCore=$multitenancy_ef_version."
  exit 1
fi

# Every package must carry the shared metadata. A bare `grep -q` would abort
# without saying what is missing, so each check names the field and the package.
require_nuspec_field() {
  local nuspec="$1"
  local package_id="$2"
  local pattern="$3"
  local label="$4"

  if ! grep -q "$pattern" <<< "$nuspec"; then
    echo "::error::$package_id is missing $label in its nuspec."
    exit 1
  fi
}

for nuspec in "$core_nuspec" "$data_nuspec" "$ef_nuspec" "$aspnet_nuspec" "$validation_nuspec" "$di_nuspec" "$cli_nuspec" "$http_nuspec" "$mail_nuspec" "$permission_nuspec" "$web_nuspec" "$multitenancy_nuspec" "$multitenancy_ef_nuspec" "$admin_nuspec" "$admin_aspnet_nuspec" "$admin_ef_nuspec"; do
  package_id="$(grep -oP '(?<=<id>)[^<]+' <<< "$nuspec" | head -n 1)"

  require_nuspec_field "$nuspec" "$package_id" '<readme>README.md</readme>' 'the README'
  require_nuspec_field "$nuspec" "$package_id" '<license type="expression">MIT</license>' 'the MIT license expression'
  require_nuspec_field "$nuspec" "$package_id" '<authors>TheJavaZ</authors>' 'the author'
  require_nuspec_field "$nuspec" "$package_id" '<repository ' 'the repository URL'
  require_nuspec_field "$nuspec" "$package_id" '<projectUrl>https://github.com/TheJavaZ/Laranet</projectUrl>' 'the project URL'
  require_nuspec_field "$nuspec" "$package_id" '<releaseNotes>https://github.com/TheJavaZ/Laranet/blob/main/CHANGELOG.md</releaseNotes>' 'the release-notes URL'
  require_nuspec_field "$nuspec" "$package_id" '<icon>laranet-app-icon.png</icon>' 'the package icon'
  require_nuspec_field "$nuspec" "$package_id" '<description>' 'a description'
  require_nuspec_field "$nuspec" "$package_id" '<tags>' 'tags'
done

for package in "$core_package" "$data_package" "$ef_package" "$aspnet_package" "$validation_package" "$di_package" "$cli_package" "$http_package" "$mail_package" "$permission_package" "$web_package" "$multitenancy_package" "$multitenancy_ef_package" "$admin_package" "$admin_aspnet_package" "$admin_ef_package"; do
  if ! unzip -Z1 "$package" | grep 'laranet-app-icon.png' >/dev/null; then
    echo "::error::$package does not contain the Laranet package icon."
    exit 1
  fi
done

echo "Production packages passed validation (version $core_version)."
