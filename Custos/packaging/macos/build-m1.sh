#!/bin/bash
set -euo pipefail

PROJECT_ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
DOTNET_BIN="${DOTNET_BIN:-dotnet}"
BUILD_ROOT="$(mktemp -d /private/tmp/custos-macos-build.XXXXXX)"
APP_DIR="$BUILD_ROOT/Custos.app"
DMG_STAGE="$BUILD_ROOT/instalator"
ZIP_PATH="$PROJECT_ROOT/dist/Custos-macOS-Apple-Silicon-v0.8.0.zip"
DMG_PATH="$PROJECT_ROOT/dist/Custos-macOS-Apple-Silicon-v0.8.0.dmg"
CONTENTS_DIR="$APP_DIR/Contents"
MACOS_DIR="$CONTENTS_DIR/MacOS"
RESOURCES_DIR="$CONTENTS_DIR/Resources"

trap 'rm -rf "$BUILD_ROOT"' EXIT
mkdir -p "$MACOS_DIR" "$RESOURCES_DIR"

"$DOTNET_BIN" publish \
  "$PROJECT_ROOT/src/RegistroParroquial/RegistroParroquial.csproj" \
  -c Release \
  -r osx-arm64 \
  --self-contained true \
  --no-restore \
  -o "$MACOS_DIR"

cp "$PROJECT_ROOT/packaging/macos/Info.plist" "$CONTENTS_DIR/Info.plist"
cp "$PROJECT_ROOT/packaging/macos/Custos.icns" "$RESOURCES_DIR/Custos.icns"
chmod +x "$MACOS_DIR/Custos"
codesign --force --deep --sign - "$APP_DIR"
codesign --verify --deep --strict "$APP_DIR"
/usr/bin/ditto -c -k --sequesterRsrc --keepParent "$APP_DIR" "$ZIP_PATH"

mkdir -p "$DMG_STAGE"
/usr/bin/ditto "$APP_DIR" "$DMG_STAGE/Custos.app"
ln -s /Applications "$DMG_STAGE/Applications"
cp "$PROJECT_ROOT/packaging/macos/INSTRUKCJA-TESTY.txt" "$DMG_STAGE/INSTRUKCJA-TESTY.txt"
hdiutil create \
  -volname "Custos 0.8.0" \
  -srcfolder "$DMG_STAGE" \
  -ov \
  -format UDZO \
  "$DMG_PATH"

echo "$ZIP_PATH"
echo "$DMG_PATH"
