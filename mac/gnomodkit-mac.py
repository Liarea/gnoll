#!/usr/bin/env python3
"""
gnomodkit-mac -- Mac-native build pipeline for Gnoll (Gnomoria Mod Loader).

Replaces the Windows toolchain (de4dot/ildasm/ilasm/msbuild/IL patches) with:
  publicizer + dotnet build + Harmony runtime patches (see MacHookPatches.cs).

Targets:
  sdk        publicize the game assemblies into mac/sdk
  loader     build GnollModLoader + GnollBoot and deploy into the app bundle
  mod:<Name> build one mod from "Gnoll Mods/<Name>" and install it
  mod:all    build and install every mod
  install    full install into a clean app: sdk + loader + mod:all
  uninstall  restore the original exe and remove all Gnoll files
  release    build dist/GnollInstaller-mac.zip (self-contained installer app)
  run        launch the modded app (foreground)
  clean      remove mac build staging

Use --app <path-to.app> to override the configured bundle for one run.

Name mapping:
  Mods written against the Windows deobfuscated SDK may use names like
  "method_39" that don't exist in the (unobfuscated) Mac assembly.
  Add mappings to mac/namemap.json:
    { "default": {"old": "new"},  "mods": { "<ModName>": {"old": "new"} } }
  Unmapped names show up as compile errors; find the real name in
  build/mac-decompiled and add it once -- rebuilds are automatic after that.
"""

import argparse
import json
import os
import shutil
import subprocess
import sys

MAC_DIR = os.path.dirname(os.path.abspath(__file__))
REPO_DIR = os.path.dirname(MAC_DIR)
MODS_SRC_DIR = os.path.join(REPO_DIR, "Gnoll Mods")
SDK_DIR = os.path.join(MAC_DIR, "sdk")
STAGE_DIR = os.path.join(MAC_DIR, "build", "mods")
NAMEMAP_FILE = os.path.join(MAC_DIR, "namemap.json")
CONFIG_FILE = os.path.join(MAC_DIR, "gnomodkit-mac.json")

DOTNET_ENV = dict(os.environ,
                  DOTNET_ROOT=os.path.expanduser("~/.dotnet"),
                  DOTNET_ROLL_FORWARD="Major",
                  PATH=os.path.expanduser("~/.dotnet") + ":"
                       + os.path.expanduser("~/.dotnet/tools") + ":"
                       + os.environ.get("PATH", ""))

LUA_MODINFO = "ModInfo.lua"


def log(msg):
    print(f"-- {msg}")


def die(msg):
    print(f"!! {msg}", file=sys.stderr)
    sys.exit(1)


def run(cmd, **kw):
    print("   $ " + " ".join(cmd))
    return subprocess.run(cmd, env=DOTNET_ENV, **kw)


def load_config():
    if os.path.exists(CONFIG_FILE):
        with open(CONFIG_FILE) as f:
            return json.load(f)
    cfg = {}
    default_app = os.path.expanduser(
        "~/Library/Application Support/Steam/steamapps/common/Gnomoria/Gnomoria copy.app")
    print(f"Path to Gnomoria .app bundle? [default: {default_app}]")
    entered = input("> ").strip()
    cfg["app_bundle"] = entered or default_app
    with open(CONFIG_FILE, "w") as f:
        json.dump(cfg, f, indent=2)
    return cfg


def load_namemap():
    if os.path.exists(NAMEMAP_FILE):
        with open(NAMEMAP_FILE) as f:
            return json.load(f)
    return {"default": {}, "mods": {}}


CFG = None


def app_macos_dir():
    d = os.path.join(CFG["app_bundle"], "Contents", "MacOS")
    if not os.path.isdir(d):
        die(f"App bundle MacOS dir not found: {d}")
    return d


def enabled_mods_dir():
    d = os.path.join(app_macos_dir(), "Gnoll Mods", "enabled")
    os.makedirs(d, exist_ok=True)
    return d


# ---------------------------------------------------------------- targets

def target_sdk():
    log("Building SDK (publicizing game assemblies)")
    macos = app_macos_dir()
    os.makedirs(SDK_DIR, exist_ok=True)
    # prefer the untouched original if the app already runs a publicized exe
    game_exe = os.path.join(macos, "Gnomoria.orig.exe")
    if not os.path.exists(game_exe):
        game_exe = os.path.join(macos, "Gnomoria.exe")
    for src, out in [(game_exe, "Gnomoria.exe"),
                     (os.path.join(macos, "gnomorialib.dll"), "gnomorialib.dll")]:
        r = run(["assembly-publicizer", src, "-o", os.path.join(SDK_DIR, out)])
        if r.returncode != 0:
            die(f"publicizer failed for {src}")
    # Windows IL patch ##13 equivalent: mUpdateList -> IList<GameEntity>
    # (lets FasterEntityProcessing swap in its own IList implementation)
    retype_proj = os.path.join(MAC_DIR, "tools", "GnollRetype", "GnollRetype.csproj")
    r = run(["dotnet", "run", "-c", "Release", "--project", retype_proj, "--",
             os.path.join(SDK_DIR, "Gnomoria.exe"), macos])
    if r.returncode != 0:
        die("field retype failed")
    log("SDK done -> " + SDK_DIR)


def target_loader():
    log("Building GnollModLoader + GnollBoot")
    r = run(["dotnet", "build", "-c", "Release",
             os.path.join(MAC_DIR, "GnollBoot", "GnollBoot.csproj")])
    if r.returncode != 0:
        die("loader build failed")
    macos = app_macos_dir()
    out = os.path.join(MAC_DIR, "GnollBoot", "bin", "Release")
    for f in ["GnollBoot.exe", "GnollModLoader.dll", "0Harmony.dll",
              "MoonSharp.Interpreter.dll", "Newtonsoft.Json.dll"]:
        shutil.copy2(os.path.join(out, f), macos)
    # install publicized exe as the runtime assembly (Windows GnoMod.exe model)
    orig = os.path.join(macos, "Gnomoria.orig.exe")
    if not os.path.exists(orig):
        shutil.move(os.path.join(macos, "Gnomoria.exe"), orig)
        log("Backed up original exe -> Gnomoria.orig.exe")
    shutil.copy2(os.path.join(SDK_DIR, "Gnomoria.exe"),
                 os.path.join(macos, "Gnomoria.exe"))
    # kick binary that boots GnollBoot.exe (kickstart runs <basename>.exe)
    kick = os.path.join(macos, "GnollBoot.bin.osx")
    if not os.path.exists(kick):
        shutil.copy2(os.path.join(macos, "Gnomoria.bin.osx"), kick)
    # point the bundle's launch script at GnollBoot so Finder/Steam
    # launches boot Gnoll (backup kept for uninstall)
    script = os.path.join(macos, "Gnomoria")
    backup = os.path.join(macos, "Gnomoria.vanilla-launcher")
    with open(script) as f:
        content = f.read()
    if "GnollBoot.bin.osx" not in content:
        if not os.path.exists(backup):
            shutil.copy2(script, backup)
        content = content.replace("./Gnomoria.bin.osx $@", "./GnollBoot.bin.osx $@")
        with open(script, "w") as f:
            f.write(content)
        log("Launch script now boots Gnoll (backup: Gnomoria.vanilla-launcher)")
    enabled_mods_dir()
    log("Loader deployed into app bundle")


def stage_mod_sources(name, namemap):
    """Copy mod .cs sources to staging and apply name mappings."""
    src_proj = os.path.join(MODS_SRC_DIR, name, name)
    stage = os.path.join(STAGE_DIR, name)
    if os.path.exists(stage):
        shutil.rmtree(stage)
    os.makedirs(stage)

    mapping = dict(namemap.get("default", {}))
    mapping.update(namemap.get("mods", {}).get(name, {}))
    # longest first so e.g. string_1 never clobbers string_10
    rules = sorted(mapping.items(), key=lambda kv: -len(kv[0]))

    for root, dirs, files in os.walk(src_proj):
        dirs[:] = [d for d in dirs if d not in ("bin", "obj")]
        for f in files:
            if not f.endswith(".cs"):
                continue
            rel = os.path.relpath(os.path.join(root, f), src_proj)
            dst = os.path.join(stage, rel)
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            with open(os.path.join(root, f), encoding="utf-8-sig") as fh:
                text = fh.read()
            for old, new in rules:
                text = text.replace(old, new)
            with open(dst, "w", encoding="utf-8") as fh:
                fh.write(text)

    # Mac-specific source overrides replace upstream files wholesale
    # (mac/overrides/<ModName>/<file>.cs)
    overrides = os.path.join(MAC_DIR, "overrides", name)
    if os.path.isdir(overrides):
        for root, _, files in os.walk(overrides):
            for f in files:
                if not f.endswith(".cs"):
                    continue
                rel = os.path.relpath(os.path.join(root, f), overrides)
                dst = os.path.join(stage, rel)
                os.makedirs(os.path.dirname(dst), exist_ok=True)
                shutil.copy2(os.path.join(root, f), dst)
                log(f"  override applied: {rel}")
    return stage


def generate_csproj(name, stage):
    """SDK-style csproj targeting the Mac SDK + FNA + loader."""
    macos = app_macos_dir()
    needs_newtonsoft = False
    pkg = os.path.join(MODS_SRC_DIR, name, name, "packages.config")
    if os.path.exists(pkg):
        needs_newtonsoft = "Newtonsoft.Json" in open(pkg).read()
    needs_harmony = False
    for root, _, files in os.walk(stage):
        for f in files:
            if f.endswith(".cs") and "HarmonyLib" in open(os.path.join(root, f)).read():
                needs_harmony = True
    packages = ""
    if needs_newtonsoft:
        packages += '    <PackageReference Include="Newtonsoft.Json" Version="13.0.2" />\n'
    if needs_harmony:
        packages += '    <PackageReference Include="Lib.Harmony" Version="2.2.2" />\n'

    csproj = f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net45</TargetFramework>
    <OutputType>Library</OutputType>
    <LangVersion>latest</LangVersion>
    <AssemblyName>{name}</AssemblyName>
    <AppendTargetFrameworkToOutputPath>false</AppendTargetFrameworkToOutputPath>
    <GenerateAssemblyInfo>false</GenerateAssemblyInfo>
    <DebugType>none</DebugType>
    <NoWarn>CS8632</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies" Version="1.0.3" PrivateAssets="all" />
{packages}    <Reference Include="Gnomoria"><HintPath>{SDK_DIR}/Gnomoria.exe</HintPath><Private>false</Private></Reference>
    <Reference Include="gnomorialib"><HintPath>{SDK_DIR}/gnomorialib.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="FNA"><HintPath>{macos}/FNA.dll</HintPath><Private>false</Private></Reference>
    <Reference Include="GnollModLoader"><HintPath>{os.path.join(MAC_DIR, 'GnollModLoader', 'bin', 'Release', 'GnollModLoader.dll')}</HintPath><Private>false</Private></Reference>
  </ItemGroup>
</Project>
"""
    path = os.path.join(stage, f"{name}.csproj")
    with open(path, "w") as f:
        f.write(csproj)
    return path


def install_mod_data(name, src_proj, dest_root):
    """Copy a mod's Data/Scripts dirs into enabled/<Name>/."""
    for sub in ("Data", "Scripts"):
        src = os.path.join(src_proj, sub)
        if os.path.isdir(src):
            dst = os.path.join(dest_root, name, sub)
            if os.path.exists(dst):
                shutil.rmtree(dst)
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copytree(src, dst)
            log(f"  installed {name}/{sub}")


def target_mod(name, namemap):
    skip = namemap.get("skip", {})
    if name in skip:
        log(f"SKIPPING {name}: {skip[name]}")
        return True
    src_proj = os.path.join(MODS_SRC_DIR, name, name)
    if not os.path.isdir(src_proj):
        die(f"Mod not found: {src_proj}")
    enabled = enabled_mods_dir()

    if os.path.exists(os.path.join(src_proj, LUA_MODINFO)):
        log(f"Installing Lua mod {name}")
        dst = os.path.join(enabled, name)
        os.makedirs(dst, exist_ok=True)
        shutil.copy2(os.path.join(src_proj, LUA_MODINFO), dst)
        install_mod_data(name, src_proj, enabled)
        return True

    log(f"Building DLL mod {name}")
    stage = stage_mod_sources(name, namemap)
    csproj = generate_csproj(name, stage)
    r = run(["dotnet", "build", "-c", "Release", csproj],
            capture_output=True, text=True)
    if r.returncode != 0:
        errors = [l for l in (r.stdout or "").splitlines() if " error " in l or ": error" in l]
        print(f"!! BUILD FAILED: {name}")
        for e in errors[:10]:
            print("   " + e.strip())
        print("   (fix by adding name mappings to mac/namemap.json under"
              f" mods.{name} -- real names are in build/mac-decompiled)")
        return False
    dll = os.path.join(stage, "bin", "Release", f"{name}.dll")
    shutil.copy2(dll, enabled)
    install_mod_data(name, src_proj, enabled)
    log(f"  installed {name}.dll")
    return True


def target_mod_all(namemap):
    ok, failed = [], []
    for entry in sorted(os.listdir(MODS_SRC_DIR)):
        proj = os.path.join(MODS_SRC_DIR, entry, entry)
        if not os.path.isdir(proj):
            continue
        if target_mod(entry, namemap):
            ok.append(entry)
        else:
            failed.append(entry)
    print()
    log(f"Mods built+installed ({len(ok)}): " + ", ".join(ok))
    if failed:
        log(f"Mods FAILED ({len(failed)}): " + ", ".join(failed))


def target_run():
    macos = app_macos_dir()
    env = dict(os.environ)
    env["DYLD_LIBRARY_PATH"] = env.get("DYLD_LIBRARY_PATH", "") + ":./osx/"
    log("Launching modded Gnomoria ...")
    subprocess.run(["./GnollBoot.bin.osx"], cwd=macos, env=env)


def target_uninstall():
    macos = app_macos_dir()
    launcher_backup = os.path.join(macos, "Gnomoria.vanilla-launcher")
    if os.path.exists(launcher_backup):
        shutil.move(launcher_backup, os.path.join(macos, "Gnomoria"))
        log("Restored vanilla launch script")
    orig = os.path.join(macos, "Gnomoria.orig.exe")
    if os.path.exists(orig):
        shutil.move(orig, os.path.join(macos, "Gnomoria.exe"))
        log("Restored original Gnomoria.exe")
    for f in ["GnollBoot.exe", "GnollBoot.bin.osx", "GnollModLoader.dll",
              "0Harmony.dll", "MoonSharp.Interpreter.dll", "Newtonsoft.Json.dll",
              "gnoll-boot.log", "kick-stdout.log"]:
        path = os.path.join(macos, f)
        if os.path.exists(path):
            os.remove(path)
    log("Gnoll files removed (kept 'Gnoll Mods' directory; delete manually if unwanted)")


def target_release():
    """Assemble dist/GnollInstaller.app + zip. Requires a configured app
    with loader+mods installed (run `install` first) -- mods are harvested
    from it; game-derived files are NEVER included."""
    macos = app_macos_dir()
    dist = os.path.join(MAC_DIR, "dist")
    shutil.rmtree(dist, ignore_errors=True)
    payload = os.path.join(dist, "payload")
    os.makedirs(os.path.join(payload, "loader"))

    log("Publishing GnollPrep (self-contained, arm64 + x64)")
    prep_proj = os.path.join(MAC_DIR, "tools", "GnollPrep", "GnollPrep.csproj")
    for rid, out in [("osx-arm64", "GnollPrep-arm64"), ("osx-x64", "GnollPrep-x64")]:
        outdir = os.path.join(MAC_DIR, "tools", "GnollPrep", "publish", rid)
        r = run(["dotnet", "publish", "-c", "Release", "-r", rid,
                 "--self-contained", "-p:PublishSingleFile=true",
                 "-o", outdir, prep_proj])
        if r.returncode != 0:
            die(f"GnollPrep publish failed for {rid}")
        shutil.copy2(os.path.join(outdir, "GnollPrep"), os.path.join(payload, out))

    log("Harvesting loader + mods from configured app")
    for f in ["GnollBoot.exe", "GnollModLoader.dll", "0Harmony.dll",
              "MoonSharp.Interpreter.dll", "Newtonsoft.Json.dll"]:
        shutil.copy2(os.path.join(macos, f), os.path.join(payload, "loader"))
    enabled_src = os.path.join(macos, "Gnoll Mods", "enabled")
    if not os.path.isdir(enabled_src):
        die("No mods installed in the configured app; run `install` first")
    shutil.copytree(enabled_src, os.path.join(payload, "Gnoll Mods", "enabled"))

    log("Compiling GnollInstaller.app")
    app = os.path.join(dist, "GnollInstaller.app")
    r = run(["osacompile", "-o", app,
             os.path.join(MAC_DIR, "installer", "GnollInstaller.applescript")])
    if r.returncode != 0:
        die("osacompile failed")
    res = os.path.join(app, "Contents", "Resources")
    for f in ["install.sh", "uninstall.sh"]:
        shutil.copy2(os.path.join(MAC_DIR, "installer", f), res)
        os.chmod(os.path.join(res, f), 0o755)
    shutil.move(payload, os.path.join(res, "payload"))
    for f in ["GnollPrep-arm64", "GnollPrep-x64"]:
        os.chmod(os.path.join(res, "payload", f), 0o755)

    log("Zipping")
    zip_path = os.path.join(dist, "GnollInstaller-mac.zip")
    r = run(["ditto", "-c", "-k", "--keepParent", app, zip_path])
    if r.returncode != 0:
        die("zip failed")
    log(f"Release ready: {zip_path}")


def target_clean():
    shutil.rmtree(os.path.join(MAC_DIR, "build"), ignore_errors=True)
    log("staging cleaned")


def main():
    global CFG
    parser = argparse.ArgumentParser(description="gnomodkit-mac")
    parser.add_argument("targets", nargs="+",
                        help="sdk | loader | mod:<Name> | mod:all | install | uninstall | run | clean")
    parser.add_argument("--app", dest="app",
                        help="override the configured .app bundle path for this run")
    args = parser.parse_args()
    CFG = load_config()
    if args.app:
        CFG["app_bundle"] = args.app
    namemap = load_namemap()

    for t in args.targets:
        if t == "sdk":
            target_sdk()
        elif t == "loader":
            target_loader()
        elif t == "mod:all":
            target_mod_all(namemap)
        elif t.startswith("mod:"):
            target_mod(t[4:], namemap)
        elif t == "install":
            target_sdk()
            target_loader()
            target_mod_all(namemap)
        elif t == "uninstall":
            target_uninstall()
        elif t == "release":
            target_release()
        elif t == "run":
            target_run()
        elif t == "clean":
            target_clean()
        else:
            die(f"unknown target: {t}")


if __name__ == "__main__":
    main()
