#!/bin/bash
# Gnoll for macOS -- installer
# usage: install.sh /path/to/Gnomoria.app
set -euo pipefail

APP="${1:?usage: install.sh /path/to/Gnomoria.app}"
MACOS="$APP/Contents/MacOS"
DIR="$(cd "$(dirname "$0")" && pwd)"
PAYLOAD="$DIR/payload"

if [ ! -f "$MACOS/Gnomoria.exe" ] || [ ! -f "$MACOS/Gnomoria.bin.osx" ]; then
    echo "ERROR: '$APP' does not look like the Mac Gnomoria.app" >&2
    exit 1
fi

# clear quarantine on our own bundled binaries (user consented by opening us)
xattr -dr com.apple.quarantine "$DIR" 2>/dev/null || true

ARCH="$(uname -m)"
PREP="$PAYLOAD/GnollPrep-arm64"
if [ "$ARCH" = "x86_64" ]; then
    PREP="$PAYLOAD/GnollPrep-x64"
fi

echo "== Gnoll for macOS installer =="

# keep the original exe; reuse the backup on re-install
if [ ! -f "$MACOS/Gnomoria.orig.exe" ]; then
    cp "$MACOS/Gnomoria.exe" "$MACOS/Gnomoria.orig.exe"
    echo "-- Backed up original exe -> Gnomoria.orig.exe"
fi

# prepare the game assembly locally (publicize + ##13 retype);
# game-derived binaries are never shipped in this installer
TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT
"$PREP" publicize "$MACOS/Gnomoria.orig.exe" "$TMP/Gnomoria.exe"
"$PREP" retype "$TMP/Gnomoria.exe" "$MACOS"
mv "$TMP/Gnomoria.exe" "$MACOS/Gnomoria.exe"
echo "-- Prepared game assembly"

# loader
cp "$PAYLOAD/loader/"* "$MACOS/"
if [ ! -f "$MACOS/GnollBoot.bin.osx" ]; then
    cp "$MACOS/Gnomoria.bin.osx" "$MACOS/GnollBoot.bin.osx"
fi
echo "-- Installed mod loader"

# point the bundle's launch script at GnollBoot (backup kept)
if ! grep -q "GnollBoot.bin.osx" "$MACOS/Gnomoria"; then
    cp "$MACOS/Gnomoria" "$MACOS/Gnomoria.vanilla-launcher"
    sed -i '' 's|\./Gnomoria\.bin\.osx \$@|./GnollBoot.bin.osx $@|' "$MACOS/Gnomoria"
    echo "-- Launch script now boots Gnoll (backup: Gnomoria.vanilla-launcher)"
fi

# pre-compiled mods
mkdir -p "$MACOS/Gnoll Mods"
ditto "$PAYLOAD/Gnoll Mods/enabled" "$MACOS/Gnoll Mods/enabled"
echo "-- Installed mods"

echo "== Done. Launch Gnomoria and look for the 'Gnoll Mod Loader' button. =="
