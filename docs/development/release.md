# Release Process

This document describes how Laranet packages are prepared and published.

## Versioning

Every package in a release uses the same [`MAJOR.MINOR.PATCH`](../../docs/compatibility/versioning.md)
version. The version is declared in each production `.csproj` under
`<Version>`.

Packages in a release:

- `Laranet`
- `Laranet.Data`
- `Laranet.EntityFrameworkCore`
- `Laranet.AspNetCore`
- `Laranet.AspNetCore.Validation`
- `Laranet.DependencyInjection`
- `Laranet.Admin`
- `Laranet.Admin.AspNetCore`
- `Laranet.Admin.EntityFrameworkCore`
- `Laranet.Http`
- `Laranet.Mail`
- `Laranet.MultiTenancy`
- `Laranet.MultiTenancy.EntityFrameworkCore`
- `Laranet.Permission`
- `Laranet.Web`
- `Laranet.Cli`

The release workflow fails when the tag does not match every declared version.

## Public API review

Before a release, review the public surface:

### API compatibility gate

`Directory.Build.targets` turns on `EnablePackageValidation` for the seven packages
in the `1.0` surface and packs each of them against the published baseline
(`PackageValidationBaselineVersion`). A breaking change fails `dotnet pack` with an
ApiCompat error such as `CP0002`, and it fails in CI and in the release workflow
alike because both pack through that file.

- The baseline is the last published version. Bump it only when a new baseline has
  been deliberately approved, as part of releasing.
- `Laranet.Admin.*` is exempt: it is experimental and outside the `1.0` surface
  (the Version 5 scope decision) until it graduates in `1.x`.
- Approving an intentional breaking change means updating the baseline in
  `Directory.Build.targets` in the same pull request, so the approval is visible in
  review.

The gate is only useful if it is observed to fail: temporarily removing a public
member must make `dotnet pack` fail with `CP0002`.

### Surface checklist

- Public types exist only in the package that needs them. `Laranet` remains empty
  until it has a justified shared abstraction.
- Extension methods live in their documented namespaces:
  `Laranet.Data.Extensions`, `Laranet.EntityFrameworkCore.Extensions`, and
  `Laranet.AspNetCore.Extensions`. `AddLaranetHttp` follows the native
  `Microsoft.Extensions.DependencyInjection` convention, and
  `Laranet.AspNetCore.Validation` uses its own namespace.
- Every public member has XML documentation. The build treats missing documentation
  as an error.
- `PagedResult<T>` remains the only pagination result type.
- No EF Core or ASP.NET Core dependency leaks into `Laranet.Data`.
- The CLI is distributed as a .NET tool and does not expose a runtime API.

## Package metadata

CI validates the generated `.nuspec` files for every release package:

- Package ID, synchronized version, description, and tags.
- MIT license expression, author, and repository URL.
- `README.md`, project URL, and release-notes URL.
- The shared package icon (`laranet_icon_out_wallpaper.png`).
- `Laranet.Data` has no framework dependencies.
- `Laranet.EntityFrameworkCore` depends on `Laranet.Data` and EF Core only.
- `Laranet.AspNetCore` references the ASP.NET Core shared framework and
  `Laranet.Data`.
- `Laranet.AspNetCore.Validation` references the ASP.NET Core shared framework and
  `FluentValidation`, and does not depend on other Laranet packages.
- `Laranet.Http` references `Microsoft.Extensions.Http` and does not depend on
  ASP.NET Core.
- `Laranet.Cli` is a `DotnetTool` package with the `laranet` command.

`Laranet.Admin` is experimental. It is published on NuGet alongside the other
packages but is excluded from the `1.0` compatibility gate and from the Version 5
surface until its real-application validation and API review are complete (see the
[Version 5 scope decision](../roadmap/v5.md)).

## Preparing a release

1. Confirm the scope in the [roadmap](../roadmap/README.md).
2. Update `CHANGELOG.md` with the release notes and date.
3. Update `<Version>` in every production `.csproj`.
4. Run the full validation locally:

   ```bash
   dotnet build Laranet.slnx --configuration Release
   dotnet test Laranet.slnx --configuration Release --no-build
   ```

5. Pack and inspect the packages locally. `dotnet pack` also runs the API
   compatibility gate, so a breaking change fails here rather than in CI:

   ```bash
   mkdir -p artifacts/packages
   for project in src/*/Laranet*.csproj; do
     dotnet pack "$project" --configuration Release --no-build --output artifacts/packages
   done

   version="$(grep -oP '(?<=<Version>)[^<]+' src/Laranet/Laranet.csproj | head -n 1)"
   bash .github/scripts/verify-packages.sh artifacts/packages "$version"
   ```

   The loop picks up all sixteen packages, including the two optional framework
   integrations and the three experimental `Laranet.Admin.*` packages;
   `verify-packages.sh` fails if any is missing.

6. Commit the version and changelog changes.
7. Tag the commit and push the tag:

   ```bash
   git tag v0.4.15
   git push origin v0.4.15
   ```

The tag triggers `.github/workflows/release.yml`, which repeats the build, tests,
package verification, SBOM generation, and provenance attestation before publishing.

## Automated publication

`.github/workflows/release.yml` runs on `v*` tags and can also be started manually
with a version input.

The workflow:

1. Resolves the version from the tag (`v0.4.15` becomes `0.4.15`).
2. Verifies that every production project declares the same version.
3. Restores, builds, and runs the full test suite.
4. Packs the sixteen packages.
5. Verifies that exactly sixteen `.nupkg` files were produced with the expected
   version and valid metadata.
6. Generates an SPDX 2.2 SBOM over the packed files and uploads it as a
   `sbom-<version>` artifact.
7. Attests build provenance for every `.nupkg`.
8. Requests a short-lived NuGet API key through GitHub OIDC.
9. Pushes the packages to NuGet.org with `--skip-duplicate`.

CI and the release workflow share `.github/scripts/verify-packages.sh`, so a package
that fails metadata or dependency validation in CI cannot be published.

### SBOM

The workflow restores the tool pinned in `.config/dotnet-tools.json` and generates a
manifest over the packed files:

```bash
DOTNET_ROLL_FORWARD=LatestMajor dotnet sbom-tool Generate \
  -b artifacts/packages -bc . -pn Laranet -pv "$VERSION" -ps TheJavaZ -m artifacts/sbom
```

The output is an SPDX 2.2 document listing the packed packages together with their
resolved dependency closure, uploaded as the `sbom-<version>` artifact. The tool
targets `net8.0`, which is why the release sets `DOTNET_ROLL_FORWARD`. CI runs
`dotnet tool restore` so a broken tool pin fails before a release is attempted.

### Signing and attestations

Two mechanisms were evaluated for `1.0`:

| Mechanism | Decision | Reasoning |
| --- | --- | --- |
| GitHub artifact attestations | **Adopted** | The repository is public, so signing costs nothing and verification needs only `gh`. The workflow already had `id-token: write`; it adds `attestations: write` and attests every `.nupkg` before publication. |
| NuGet package signing | **Deferred** | Needs a code-signing certificate plus key management (HSM or Azure Trusted Signing) and an annual cost that the project cannot currently justify. Revisit when there is funding for a certificate. |

An attestation proves a package was produced by this workflow in this repository; it
does not make the package tamper-proof on NuGet.org, which is what certificate
signing would add. That gap is accepted for `1.0` and is the reason signing stays on
the roadmap rather than being closed.

Verify a downloaded package against the recorded attestations:

```bash
gh attestation verify Laranet.Data.0.4.15.nupkg -R TheJavaZ/Laranet
```

### Trusted Publishing

The release workflow uses [NuGet Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing)
instead of a long-lived API key. The workflow requests an OIDC token, exchanges it
for a temporary key valid for one hour, and publishes the packages.

The NuGet.org policy must match the repository:

| Field | Value |
| --- | --- |
| Policy name | `Laranet-GitHub-Actions` |
| Package owner | `ThejavaZ` |
| Repository owner | `ThejavaZ` |
| Repository | `Laranet` |
| Workflow file | `release.yml` |
| Environment | Empty |
| Scopes | Push new packages and package versions |
| Glob patterns | `Laranet`, `Laranet.Data`, `Laranet.EntityFrameworkCore`, `Laranet.AspNetCore`, `Laranet.AspNetCore.Validation`, `Laranet.Cli`, `Laranet.Http`, `Laranet.Mail`, `Laranet.MultiTenancy`, `Laranet.MultiTenancy.EntityFrameworkCore`, `Laranet.Permission`, `Laranet.Web` |

The `user` input of `NuGet/login@v1` must be the NuGet.org account username. The
workflow currently uses `ThejavaZ`.

No `NUGET_API_KEY` secret is required. Private repositories may show the policy as
temporarily active for seven days until the first successful publish provides the
repository and owner IDs.

No GitHub Packages feed is used. Publication targets NuGet.org only.

## Manual publication

If the workflow is unavailable, publish the locally packed files with a personal
NuGet.org API key. The temporary key from the workflow is not available outside
GitHub Actions.

```bash
dotnet nuget push artifacts/packages/Laranet.0.4.15.nupkg \
  --api-key "$NUGET_API_KEY" \
  --source https://api.nuget.org/v3/index.json

# Repeat for the other nine packages.
```

`--skip-duplicate` makes retries safe when a package version already exists.

## After publication

1. Verify the package pages on NuGet.org.
2. Install the packages in a clean directory and run a build.
3. Confirm the CLI installs and reports the expected version:

   ```bash
   dotnet tool install --global Laranet.Cli --version 0.4.15
   laranet --version
   ```

4. Update the changelog with the release date and link to the tag.
5. Close the corresponding roadmap items.

## Rollback

NuGet.org does not allow deleting a published version, and users may already depend
on it. A rollback is therefore a forward fix:

1. Unlist the bad version on NuGet.org so new installs resolve to the previous good
   version. Lock files that already resolved are unaffected.
2. Fix the defect on `main` and add a regression test that reproduces it.
3. Bump `<Version>` in every production project and update `CHANGELOG.md`, naming
   both the bad version and its replacement.
4. Publish the patch through the normal release workflow.
5. If the bad version was a security problem, follow the CVE response policy below
   and publish a GitHub Security Advisory.

Do not delete packages, move a published tag, or rewrite history: the release
workflow, the attestations, and the SBOM all reference the original commit.

## Security vulnerability response

### Reporting

Report vulnerabilities through GitHub private vulnerability reporting:

```text
https://github.com/TheJavaZ/Laranet/security/advisories/new
```

Do not open a public issue for an unpatched vulnerability.

### Response targets

| Severity (CVSS) | Fix target | Shipping |
| --- | --- | --- |
| Critical (9.0–10.0) | 7 days | Patch release as soon as the fix exists |
| High (7.0–8.9) | 30 days | Patch release |
| Moderate (4.0–6.9) | 90 days | Next release, sooner if known to be exploited |
| Low (0.1–3.9) | Next scheduled release | Normal cadence |

When a target cannot be met, publish the advisory with the workaround and the
expected fix date rather than staying silent.

### What ships when

- A vulnerability in a direct dependency of a shipped package: bump it in
  `Directory.Packages.props` and release a patch.
- A vulnerability only in tests, samples, or build tooling: fix it on `main` without
  a package release, unless it changes how published artifacts are reproduced.

### Verification

NuGet audit covers direct and transitive dependencies (`Directory.Build.props`), and
`TreatWarningsAsErrors` turns `NU1901`–`NU1904` into build failures. An unfixed
advisory therefore blocks CI instead of being noticed late.

If a dependency has no fix on its supported line, waive it explicitly in
`Directory.Build.props` with `<NoWarn>`, a comment naming the advisory, and the date
it will be re-evaluated. A waiver without both is not allowed.

### Communication

- Publish a GitHub Security Advisory for anything affecting a shipped package.
- Reference the CVE identifier in the changelog entry.
- Credit the reporter unless they ask not to be named.

## Related

- [Versioning policy](../compatibility/versioning.md)
- [Support policy](../compatibility/support-policy.md)
- [Testing](testing.md)
