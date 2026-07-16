#!/bin/bash
# Gnoll for macOS -- uninstaller
# usage: uninstall.sh /path/to/Gnomoria.app
set -euo pipefail

APP="${1:?usage: uninstall.sh /path/to/Gnomoria.app}"
MACOS="$APP/Contents/MacOS"

if [ -f "$MACOS/Gnomoria.vanilla-launcher" ]; then
    mv "$MACOS/Gnomoria.vanilla-launcher" "$MACOS/Gnomoria"
    echo "-- Restored vanilla launch script"
fi
if [ -f "$MACOS/Gnomoria.orig.exe" ]; then
    mv "$MACOS/Gnomoria.orig.exe" "$MACOS/Gnomoria.exe"
    echo "-- Restored original Gnomoria.exe"
fi
rm -f "$MACOS/GnollBoot.exe" "$MACOS/GnollBoot.bin.osx" \
      "$MACOS/GnollModLoader.dll" "$MACOS/0Harmony.dll" \
      "$MACOS/MoonSharp.Interpreter.dll" "$MACOS/Newtonsoft.Json.dll" \
      "$MACOS/gnoll-boot.log" "$MACOS/kick-stdout.log"
echo "-- Removed Gnoll files (kept 'Gnoll Mods' directory; delete manually if unwanted)"
echo "== Gnoll uninstalled =="
