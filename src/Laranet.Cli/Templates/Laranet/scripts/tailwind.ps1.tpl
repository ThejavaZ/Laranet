# Tailwind CSS v4 standalone CLI: no Node.js, npm, or Vite required.
# The binary is pinned, verified against the release checksums, and cached
# outside the repository so repeated builds do not download it again.
$ErrorActionPreference = 'Stop'

$version = 'v4.3.5'
$releaseUrl = "https://github.com/tailwindlabs/tailwindcss/releases/download/$version"
$root = Split-Path -Parent $PSScriptRoot
$input = Join-Path $root 'Styles/app.css'
$output = Join-Path $root 'wwwroot/css/app.css'
$cacheDir = if ($env:LARANET_TAILWIND_DIR) { $env:LARANET_TAILWIND_DIR } else { Join-Path $HOME '.laranet/tools' }

$arch = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture

$asset = switch ($arch) {
    'X64'   { 'tailwindcss-windows-x64.exe' }
    'Arm64' { 'tailwindcss-windows-x64.exe' }
    default { throw "Unsupported Windows architecture: $arch" }
}

$binary = Join-Path $cacheDir "tailwindcss-$version.exe"

if (-not (Test-Path -LiteralPath $binary)) {
    New-Item -ItemType Directory -Path $cacheDir -Force | Out-Null
    $temp = "$binary.$PID"
    Invoke-WebRequest -Uri "$releaseUrl/$asset" -OutFile $temp
    $sums = Invoke-WebRequest -Uri "$releaseUrl/sha256sums.txt" | Out-String
    $expected = ($sums -split "`n" | Where-Object { $_ -match "\s(\./)?$asset$" } | Select-Object -First 1) -split '\s+')[0]
    $actual = (Get-FileHash -Path $temp -Algorithm SHA256).Hash.ToLowerInvariant()

    if (-not $expected -or $actual -ne $expected.ToLowerInvariant()) {
        Remove-Item -LiteralPath $temp -Force
        throw "Checksum mismatch for $asset"
    }

    Move-Item -LiteralPath $temp -Destination $binary -Force
}

$outputDir = Split-Path -Parent $output
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null

$arguments = @('--input', $input, '--output', $output)
if ($args -contains '--watch') { $arguments += '--watch' } else { $arguments += '--minify' }

& $binary @arguments
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# Tailwind skips writing when the CSS is unchanged; touch the output so MSBuild's
# incremental Inputs/Outputs check does not re-run this target on every build.
if ($args -notcontains '--watch') { (Get-Item -LiteralPath $output).LastWriteTimeUtc = [DateTime]::UtcNow }
