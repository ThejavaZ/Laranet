#!/usr/bin/env sh
# Tailwind CSS v4 standalone CLI: no Node.js, npm, or Vite required.
# The binary is pinned, verified against the release checksums, and cached
# outside the repository so repeated builds do not download it again.
set -eu

VERSION="v4.3.5"
RELEASE_URL="https://github.com/tailwindlabs/tailwindcss/releases/download/$VERSION"
ROOT="$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)"
INPUT="$ROOT/Styles/app.css"
OUTPUT="$ROOT/wwwroot/css/app.css"
CACHE_DIR="${LARANET_TAILWIND_DIR:-$HOME/.laranet/tools}"

case "$(uname -s):$(uname -m)" in
    Linux:x86_64)    ASSET="tailwindcss-linux-x64" ;;
    Linux:aarch64)   ASSET="tailwindcss-linux-arm64" ;;
    Linux:arm64)     ASSET="tailwindcss-linux-arm64" ;;
    Darwin:x86_64)   ASSET="tailwindcss-macos-x64" ;;
    Darwin:arm64)    ASSET="tailwindcss-macos-arm64" ;;
    *)
        echo "error: no standalone Tailwind binary for this platform." >&2
        echo "Download the matching asset from $RELEASE_URL and set LARANET_TAILWIND_DIR." >&2
        exit 1
        ;;
esac

BINARY="$CACHE_DIR/tailwindcss-$VERSION"

if [ ! -x "$BINARY" ]; then
    mkdir -p "$CACHE_DIR"
    TEMP="$BINARY.$$"

    curl -fsSL "$RELEASE_URL/$ASSET" -o "$TEMP"
    EXPECTED="$(curl -fsSL "$RELEASE_URL/sha256sums.txt" | awk -v asset="$ASSET" '{ name = $2; sub(/^\.\//, "", name); if (name == asset) print $1 }')"

    if [ -z "$EXPECTED" ]; then
        echo "error: checksum for $ASSET not found in sha256sums.txt" >&2
        rm -f "$TEMP"
        exit 1
    fi

    if command -v sha256sum >/dev/null 2>&1; then
        ACTUAL="$(sha256sum "$TEMP" | awk '{ print $1 }')"
    else
        ACTUAL="$(shasum -a 256 "$TEMP" | awk '{ print $1 }')"
    fi

    if [ "$ACTUAL" != "$EXPECTED" ]; then
        echo "error: checksum mismatch for $ASSET" >&2
        rm -f "$TEMP"
        exit 1
    fi

    chmod +x "$TEMP"
    mv "$TEMP" "$BINARY"
fi

mkdir -p "$(dirname -- "$OUTPUT")"

if [ "${1:-}" = "--watch" ]; then
    exec "$BINARY" --input "$INPUT" --output "$OUTPUT" --watch
fi

"$BINARY" --input "$INPUT" --output "$OUTPUT" --minify
# Tailwind skips writing when the CSS is unchanged; touch the output so MSBuild's
# incremental Inputs/Outputs check does not re-run this target on every build.
touch "$OUTPUT"
