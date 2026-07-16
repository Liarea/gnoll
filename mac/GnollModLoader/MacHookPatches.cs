using System;
using Game;
using Game.GUI;
using Game.GUI.Controls;
using HarmonyLib;

namespace GnollModLoader
{
    /**
     * Mac-native replacement for Gnoll's static IL patches (##3..##26).
     * The Windows build reaches HookManager's static entry points via IL
     * inserted into GnoMod.exe; here the same entry points are invoked
     * from Harmony patches applied at boot by GnollBoot.
     */
    public static class MacHookPatches
    {
        public static void Install()
        {
            var harmony = new Harmony("com.gnoll.machooks");
            harmony.PatchAll(typeof(MacHookPatches).Assembly);
            Logger.Log("-- Mac hook layer installed");
        }
    }

    // ##3 Hook for IngameHUDInit
    [HarmonyPatch(typeof(GuiManager), nameof(GuiManager.CreateInGameHUD))]
    internal static class MacPatch_GuiManager_CreateInGameHUD
    {
        public static void Postfix(GuiManager __instance)
        {
            HookManager.HookInGameHUDInit(__instance.HUD, __instance.Manager);
        }
    }

    // ##6 Hooks for ingame update (Windows: GnomanEmpire.method_2 -> Mac: UpdatePlaying)
    [HarmonyPatch(typeof(GnomanEmpire), "UpdatePlaying")]
    internal static class MacPatch_GnomanEmpire_UpdatePlaying
    {
        public static void Postfix(GnomanEmpire __instance, float dt)
        {
            float gameTimeDelta = dt * (float)__instance.World.GameSpeed;
            HookManager.HookUpdateInGame(dt, gameTimeDelta);
        }
    }

    // ##7 / ##8 Hooks around new game generation.
    // On Mac, StartNewGame(CreateWorldOptions) contains both patch points:
    // prefix = before anything, postfix = after SetModFolders+ReadDefs but
    // before the CreateWorldLoadScreen task generates the world.
    [HarmonyPatch(typeof(GnomanEmpire), nameof(GnomanEmpire.StartNewGame))]
    internal static class MacPatch_GnomanEmpire_StartNewGame
    {
        public static void Prefix(CreateWorldOptions worldOptions)
        {
            HookManager.HookOnStartNewGame_before(worldOptions);
        }

        public static void Postfix(CreateWorldOptions worldOptions)
        {
            HookManager.HookOnStartNewGame_afterReadDefs(worldOptions);
        }
    }

    // ##10 Hook for import/export menu buttons.
    // Windows hijacked a Y coordinate mid-ctor; here we append after the
    // ctor finished and grow the panel/window by whatever the hook added.
    [HarmonyPatch(typeof(ImportExportMenu), MethodType.Constructor, new Type[] { typeof(Manager) })]
    internal static class MacPatch_ImportExportMenu_Ctor
    {
        public static void Postfix(ImportExportMenu __instance, Manager manager)
        {
            int y = 0;
            foreach (Control control in __instance.mButtonPanel.Controls)
            {
                int bottom = control.Top + control.Height + control.Margins.Bottom;
                if (bottom > y)
                    y = bottom;
            }
            int newY = HookManager.HookImportExportListInit(y, __instance, manager);
            int growth = newY - y;
            if (growth > 0)
            {
                __instance.mButtonPanel.Height += growth;
                __instance.Height += growth;
            }
        }
    }

    // ##11 Hook for main menu init (fires the MainMenuGuiInit event which
    // adds the "Gnoll Mod Loader" button; then re-center the panel since
    // on Windows the button was inserted before layout finished).
    [HarmonyPatch(typeof(MainMenuWindow), MethodType.Constructor, new Type[] { typeof(Manager) })]
    internal static class MacPatch_MainMenuWindow_Ctor
    {
        public static void Postfix(MainMenuWindow __instance, Manager manager)
        {
            // The ctor adds +200 bottom spacing after the Exit button; on
            // Windows this hook runs before that. Rewind the spacing so the
            // Gnoll button joins the button stack, then restore and re-center.
            __instance.mControlPanel.Height -= 200;
            HookManager.HookMainMenuGuiInit(__instance, manager);
            __instance.mControlPanel.Height += 200;
            __instance.CenterPanel();
        }
    }

    // ##12 Hook for character job completion (call site lives in JobBoard.CompleteJob)
    [HarmonyPatch(typeof(JobBoard), nameof(JobBoard.CompleteJob), new Type[] { typeof(Job), typeof(Character) })]
    internal static class MacPatch_JobBoard_CompleteJob
    {
        public static void Postfix(Job job, Character character)
        {
            HookManager.HookOnJobComplete_after(job, character);
        }
    }

    // ##22 Hooks around entity spawn (Windows: GameEntityManager.method_8 -> Mac: Spawn)
    [HarmonyPatch(typeof(GameEntityManager), "Spawn")]
    internal static class MacPatch_GameEntityManager_Spawn
    {
        public static void Prefix(GameEntity ent)
        {
            HookManager.HookOnEntitySpawn_before(ent);
        }

        public static void Postfix(GameEntity ent)
        {
            HookManager.HookOnEntitySpawn_after(ent);
        }
    }

    // ##26 Hook for ingame window switching
    [HarmonyPatch(typeof(InGameHUD), nameof(InGameHUD.ShowWindow))]
    internal static class MacPatch_InGameHUD_ShowWindow
    {
        public static void Postfix(Window window)
        {
            HookManager.HookIngameHudShowWindow_after(window);
        }
    }
}
