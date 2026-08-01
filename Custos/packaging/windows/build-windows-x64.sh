#!/bin/bash
set -euo pipefail

PROJECT_ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
DOTNET_BIN="${DOTNET_BIN:-dotnet}"
BUILD_ROOT="$(mktemp -d /private/tmp/custos-windows-build.XXXXXX)"
PUBLISH_DIR="$BUILD_ROOT/Custos"
ZIP_PATH="$PROJECT_ROOT/dist/Custos-Windows-10-11-x64-v0.8.0.zip"
TEMP_ZIP="$PROJECT_ROOT/dist/.Custos-Windows-10-11-x64-v0.8.0.tmp.zip"

trap 'rm -rf "$BUILD_ROOT"' EXIT
mkdir -p "$PUBLISH_DIR"

"$DOTNET_BIN" publish \
  "$PROJECT_ROOT/src/RegistroParroquial/RegistroParroquial.csproj" \
  -c Release \
  -r win-x64 \
  --self-contained true \
  --no-restore \
  -o "$PUBLISH_DIR"

cp "$PROJECT_ROOT/packaging/windows/INSTRUKCJA.txt" "$PUBLISH_DIR/INSTRUKCJA.txt"

cd "$BUILD_ROOT"
/usr/bin/zip -q -r "$TEMP_ZIP" Custos
mv -f "$TEMP_ZIP" "$ZIP_PATH"

echo "$ZIP_PATH"
