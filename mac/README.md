# Gnoll for macOS

A native macOS port of [Gnoll](https://github.com/Nefaro/gnoll), the Gnomoria
mod loader and SDK. No Wine, no Windows toolchain — it runs inside the
official Mac version of Gnomoria (the FNA port by Ethan "flibit" Lee that
ships with the game on Steam).

Everything Mac-specific lives in this `mac/` directory; nothing in the
upstream tree is modified.

## Status

- Mod loader fully working: mod manager UI, Harmony patches, DLL mods,
  Lua mods, save-game hooks
- All 24 bundled mods build and load (including FasterEntityProcessing)
- Tested on Apple Silicon (via Rosetta 2 — the Mac game build is x86_64)

## Installing (release build)

1. Download `GnollInstaller-mac.zip` from Releases and unzip.
2. Right-click `GnollInstaller.app` → Open (it is unsigned, so the first
   launch must be via right-click → Open).
3. Select your `Gnomoria.app` when prompted
   (usually `~/Library/Application Support/Steam/steamapps/common/Gnomoria/Gnomoria.app`).
4. Launch Gnomoria as usual. You should see a "Gnoll Mod Loader" button on
   the main menu; enable mods there and restart.

The installer keeps backups (`Gnomoria.orig.exe`, `Gnomoria.vanilla-launcher`)
and ships an uninstaller script that restores them.

The game's assemblies are processed locally on your machine (like the
Windows installer applies its patches locally) — no game-derived binaries are
distributed.

## Installing (from source)

Requirements: the .NET 8 SDK, plus two dotnet global tools:

```
dotnet tool install -g BepInEx.AssemblyPublicizer.Cli
dotnet tool install -g ilspycmd            # optional, for decompiling
```

Then:

```
python3 mac/gnomodkit-mac.py install --app "/path/to/Gnomoria.app"
python3 mac/gnomodkit-mac.py run
```

Targets: `sdk`, `loader`, `mod:<Name>`, `mod:all`, `install`, `uninstall`,
`run`, `clean`, `release`.

## How the port works

The Windows build of Gnoll patches the game with hand-crafted IL diffs
(ildasm → patch → ilasm). The Mac game assembly is a different (unobfuscated)
build, so instead:

- **SDK**: `assembly-publicizer` makes all game members public; a small
  Cecil tool (`mac/tools/GnollRetype`) applies the one structural change
  (patch ##13: `GameEntityManager.mUpdateList` → `IList<GameEntity>`).
  The publicized assembly is what runs at runtime — the same model as
  Windows Gnoll's `GnoMod.exe`.
- **Hooks**: the ~20 static IL hook injections (##3–##26) are replaced by
  Harmony patches (`mac/GnollModLoader/MacHookPatches.cs`) that call the
  same `HookManager` entry points.
- **Bootstrap**: MonoKickstart launches whatever `.exe` matches its own
  basename, so a copied kick binary (`GnollBoot.bin.osx`) boots
  `GnollBoot.exe`, which initializes the loader and then invokes the game's
  entry point. The app bundle's launch script is pointed at it.
- **Mods**: built from the unmodified upstream sources against the Mac SDK.
  Names that only exist in the Windows deobfuscated SDK (`method_39`,
  `list_1`, ...) are mapped to the real Mac names at build time via
  `mac/namemap.json`. Mac-specific source replacements (only needed for
  FasterEntityProcessing) live in `mac/overrides/<ModName>/`.

### Adding/updating mods

`python3 mac/gnomodkit-mac.py mod:all` rebuilds everything. If a new mod
uses an unmapped Windows-SDK name, its build fails with the name in the
error; find the real member in a decompile of the Mac `Gnomoria.exe`
(`ilspycmd`) and add one entry to `mac/namemap.json`. Everything else is
automatic.

## Credits

- [Nefaro](https://github.com/Nefaro) — Gnoll
- [minexew](https://github.com/minexew/gnomodkit) — the original gnomodkit
- Ethan "flibitijibibo" Lee — the FNA port of Gnomoria that makes a native
  Mac loader possible
- [Harmony](https://github.com/pardeike/Harmony),
  [BepInEx.AssemblyPublicizer](https://github.com/BepInEx/BepInEx.AssemblyPublicizer),
  [Mono.Cecil](https://github.com/jbevain/cecil)
