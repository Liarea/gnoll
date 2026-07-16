using System;
using System.Collections.Generic;
using Game;
using Game.GUI;
using Game.GUI.Controls;
using GameLibrary;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace GnollModLoader
{
    /**
     * This patcher runs Harmony patches.
     * It will be executed as soon as possible.
     */
    public class Patcher
    {
        public static readonly Boolean SKIP_CHAIN = false;
        public static readonly Boolean CONTINUE_CHAIN = true;

        private readonly Harmony harmony = new Harmony("com.github.nefaro.gnoll");
        private readonly HookManager hookManager;

        public Patcher(HookManager hookManager)
        {
            this.hookManager = hookManager;
        }

        public void PerformPatching()
        {
            Logger.Log("Applying patches ...");

            List<Action> patches = new List<Action> {
                // Experimental
                //ApplyPatch_Faction_PlayerSpawnStrength,

                // Debug
                //ApplyPatch_Camera_method_0,
                //ApplyPatch_Camera_method_1,

                // Real patches
                ApplyPatch_GnomanEmpire_PlayGame,
                ApplyPatch_GnomanEmpire_LoadGame,
                ApplyPatch_GnomanEmpire_SaveGame,
                ApplyPatch_GameSettings_ApplyDisplayChanges,
                ApplyPatch_MainMenuWindow,
                ApplyPatch_AIDirector_Embark,
                ApplyPatch_Item_OnSerializationComplete
            };

            foreach (Action d in patches)
            {
                d.Invoke();
            }
            Logger.Log("Applying patches ... DONE");
        }

        private void ApplyPatch_AIDirector_Embark()
        {
            var embark = typeof(AIDirector).GetMethod(nameof(AIDirector.Embark));
            var postfixPatch = typeof(Patch_AIDirector_Embark).GetMethod(nameof(Patch_AIDirector_Embark.Postfix));
            this.ApplyPatchImpl(embark, postfixPatch: postfixPatch);
        }

        private void ApplyPatch_GnomanEmpire_PlayGame()
        {
            var playGame = typeof(GnomanEmpire).GetMethod(nameof(GnomanEmpire.PlayGame));
            var prefixPatch = typeof(Patch_GnomanEmpire_PlayGame).GetMethod(nameof(Patch_GnomanEmpire_PlayGame.Prefix));
            this.ApplyPatchImpl(playGame, prefixPatch: prefixPatch);
        }

        private void ApplyPatch_GnomanEmpire_LoadGame()
        {
            var loadGame = typeof(GnomanEmpire).GetMethod(nameof(GnomanEmpire.LoadGame));
            var prefixPatch = typeof(Patch_GnomanEmpire_LoadGame).GetMethod(nameof(Patch_GnomanEmpire_LoadGame.Prefix));
            var postfixPatch = typeof(Patch_GnomanEmpire_LoadGame).GetMethod(nameof(Patch_GnomanEmpire_LoadGame.Postfix));
            this.ApplyPatchImpl(loadGame, prefixPatch: prefixPatch, postfixPatch: postfixPatch);
        }

        private void ApplyPatch_GnomanEmpire_SaveGame()
        {
            // SaveGame is a threaded method, "method_5" is the real, single threaded save game method
            var saveGame = typeof(GnomanEmpire).GetMethod(nameof(GnomanEmpire.Save));
            var prefixPatch = typeof(Patch_GnomanEmpire_SaveGame).GetMethod(nameof(Patch_GnomanEmpire_SaveGame.Prefix));
            var postfixPatch = typeof(Patch_GnomanEmpire_SaveGame).GetMethod(nameof(Patch_GnomanEmpire_SaveGame.Postfix));
            this.ApplyPatchImpl(saveGame, prefixPatch: prefixPatch, postfixPatch: postfixPatch);
        }

        private void ApplyPatch_GameSettings_ApplyDisplayChanges()
        {
            var orig = typeof(GameSettings).GetMethod(nameof(GameSettings.ApplyDisplayChanges));
            var prefixPatch = typeof(Patch_GameSettings_ApplyDisplayChanges).GetMethod(nameof(Patch_GameSettings_ApplyDisplayChanges.Prefix));
            this.ApplyPatchImpl(orig, prefixPatch: prefixPatch);
        }

        private void ApplyPatch_MainMenuWindow()
        {
            var orig = typeof(MainMenuWindow).GetConstructor(new Type[] { typeof(Manager) });
            var postfixPatch = typeof(Patch_MainMenuWindow).GetMethod(nameof(Patch_MainMenuWindow.Ctor_Postfix));
            this.ApplyPatchImpl(orig, postfixPatch: postfixPatch);
        }
        private void ApplyPatch_Item_OnSerializationComplete()
        {
            var orig = typeof(Item).GetMethod(nameof(Item.OnSerializationComplete));
            var prefixPatch = typeof(Patch_Item_OnSerializationComplete).GetMethod(nameof(Patch_Item_OnSerializationComplete.Prefix_OnSerializationComplete));
            this.ApplyPatchImpl(orig, prefixPatch: prefixPatch);
        }

        /*
        private void ApplyPatch_Button()
        {
            var orig = typeof(Button).GetConstructor(new Type[] {typeof(Manager)});
            var postfixPatch = typeof(Patch_Button).GetMethod(nameof(Patch_Button.Postfix_ctor));
            this.ApplyPatchImpl(orig, postfixPatch: postfixPatch);
        }*/

        // Experimental
        /*
        private void ApplyPatch_Faction_PlayerSpawnStrength()
        {
            var orig = typeof(Faction).GetMethod(nameof(Faction.PlayerSpawnStrength));
            var prefixPatch = typeof(Patch_Faction_PlayerSpawnStrength).GetMethod(nameof(Patch_Faction_PlayerSpawnStrength.Prefix));
            var postfixPatch = typeof(Patch_Faction_PlayerSpawnStrength).GetMethod(nameof(Patch_Faction_PlayerSpawnStrength.Postfix));
            this.ApplyPatchImpl(orig, prefixPatch: prefixPatch, postfixPatch: postfixPatch);
        }
        */


        // Debugging



        public void ApplyDirectPatch(System.Reflection.MethodBase original,
            System.Reflection.MethodInfo prefixPatch = null,
            System.Reflection.MethodInfo postfixPatch = null,
            System.Reflection.MethodInfo finalizer = null)
        {
            // Currently exactly the same signature
            // Need to think if it needs a bit more validation
            this.ApplyPatchImpl(original, prefixPatch, postfixPatch, finalizer);
        }

        private void ApplyPatchImpl(System.Reflection.MethodBase original,
            System.Reflection.MethodInfo prefixPatch = null,
            System.Reflection.MethodInfo postfixPatch = null,
            System.Reflection.MethodInfo finalizer = null)
        {
            if (prefixPatch == null && postfixPatch == null && finalizer == null)
            {
                Logger.Error($"!! Failed to apply patch: Prefix and Postfix patch are 'null'");
            }
            var patchName = (prefixPatch ?? postfixPatch ?? finalizer).DeclaringType.Name;
            try
            {
                if (original == null)
                {
                    Logger.Error($"!! Failed to apply patch '{patchName}': Cannot find original method");
                }
                harmony.Patch(original,
                    (prefixPatch != null ? new HarmonyMethod(prefixPatch) : null),
                    (postfixPatch != null ? new HarmonyMethod(postfixPatch) : null),
                    null,
                    (finalizer != null ? new HarmonyMethod(finalizer) : null)
                    );

                Logger.Log($"-- Patched {original.FullDescription()}");
            }
            catch (Exception e)
            {
                Logger.Error($"!! Failed to apply patch '{patchName}': {e}");
            }
        }
    }

    internal class Patch_GnomanEmpire_PlayGame
    {
        public static void Prefix()
        {
            // Add a hook before ingame HUD is built
            HookManager.HookInGameHUDInit_before();
        }
    }

    internal class Patch_GameSettings_ApplyDisplayChanges
    {
        public static void Prefix()
        {
            GnollMain.HookPostInit();
        }
    }

    internal class Patch_GnomanEmpire_LoadGame
    {

        public static bool Prefix(ref GnomanEmpire __instance, string fileName, bool fallenKingdom = false)
        {
            /*
            // XXX: DEBUG STUFF
            Logger.Log($"Load Game");
            __instance.string_0 = fileName;
            FileStream fileStream = null;
            string str = fallenKingdom ? GnomanEmpire.SaveFolderPath("OldWorlds\\") : GnomanEmpire.SaveFolderPath("Worlds\\");
            try
            {
                fileStream = new FileStream(str + fileName, FileMode.Open, FileAccess.Read);
                using (FileStream fileStream2 = new FileStream(str + "temp", FileMode.Create, FileAccess.ReadWrite))
                {
                    BinaryReader reader = new BinaryReader(fileStream);
                    GameSaveHeader gameSaveHeader = new GameSaveHeader(reader);
                    __instance.uint_0 = gameSaveHeader.SaveFileVersion;
                    foreach(ModFolder folder in gameSaveHeader.ModFolders)
                    {
                        //folder.Folder = folder.Folder.Replace("F:\\SteamGames\\", "H:\\Steam\\");
                        Logger.Log($"{folder.Folder}"); 
                    }
                    __instance.gameDefs_0.SetModFolders(gameSaveHeader.ModFolders);
                    SevenZipExtractor sevenZipExtractor = new SevenZipExtractor(fileStream);
                    sevenZipExtractor.ExtractFile(0, fileStream2);
                    fileStream2.Position = 0L;
                    BinaryReader reader2 = new BinaryReader(fileStream2);
                    if (__instance.task_0 != null && !__instance.task_0.IsCompleted)
                    {
                        __instance.task_0.Wait();
                    }
                    __instance.method_4();
                    __instance.gameDefs_0.ReadDefs(false);
                    __instance.camera_0 = new Camera(reader2);
                    __instance.gameEntityManager_0 = new GameEntityManager(reader2);
                    __instance.world_0.LoadWorld(reader2);
                    __instance.gameEntityManager_0.OnSerializationComplete();
                    __instance.world_0.OnSerializationComplete();
                    __instance.method_7();
                    __instance.uint_0 = 0U;
                }
            }
            catch(Exception ex) 
            {
                Logger.Error($"{ex}");
            }
            finally
            {
                if (fileStream != null)
                {
                    fileStream.Dispose();
                }
            }
            File.Delete(str + "temp");
            Logger.Log($"GAM Instance {GnomanEmpire.Instance.GetHashCode()}");
            Logger.Log($"GAM Region {GnomanEmpire.Instance.Region.GetHashCode()}");
            Logger.Log($"Region TileSelectionManager {GnomanEmpire.Instance.Region.TileSelectionManager}");
            return Patcher.SKIP_CHAIN;
            */

            return Patcher.CONTINUE_CHAIN;
        }

        public static void Postfix()
        {
            HookManager.HookLoadGame_after();
        }
    }

    internal class Patch_GnomanEmpire_SaveGame
    {
        public static void Prefix()
        {
            HookManager.HookSaveGame_before();
        }

        public static void Postfix()
        {
            HookManager.HookSaveGame_after();
        }
    }

    internal class Patch_MainMenuWindow
    {
        public static void Ctor_Postfix(ref MainMenuWindow __instance)
        {
            GnollMain.HookGnollMainMenu_after(__instance);
        }
    }



    internal class Patch_Item_OnSerializationComplete
    {
        public static bool Prefix_OnSerializationComplete(ref Item __instance)
        {
            ItemDef itemDef = GnomanEmpire.Instance.GameDefs.ItemDef(__instance.ItemID);
            if (itemDef == null)
            {
                Logger.Error($"!! Item validation FAILED; ItemDef not found for itemID = {__instance.ItemID}, materialID = {__instance.MaterialID}");
            }
            return Patcher.CONTINUE_CHAIN;
        }
    }

    internal class Patch_AIDirector_Embark
    {
        public static void Postfix()
        {
            HookManager.HookOnStartNewGame_afterEmbark();
        }
    }
}