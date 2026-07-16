using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game;
using Game.GUI;
using Game.GUI.Controls;
using GnollModLoader;
using HarmonyLib;

namespace GnollMods.FasterEntityProcessing
{
    public class DictionaryList : IList<Game.GameEntity>
    {
        private Dictionary<Game.GameEntity, Game.GameEntity> _entries;

        public int Count
        {
            get
            {
                lock (_entries)
                {
                    return _entries.Values.Count;
                }
            }
        }

        public bool IsReadOnly
        {
            get { throw new NotImplementedException(); }
        }

        public Game.GameEntity this[int index]
        {
            get { throw new NotImplementedException(); }
            set { throw new NotImplementedException(); }
        }

        public DictionaryList()
        {
            _entries = new Dictionary<Game.GameEntity, Game.GameEntity>();
        }

        public void Add(Game.GameEntity item)
        {
            _entries.Add(item, item);
        }

        public bool Contains(Game.GameEntity item)
        {
            return _entries.ContainsKey(item);
        }

        public bool Remove(Game.GameEntity item)
        {
            _entries.Remove(item);
            return true;
        }

        public int IndexOf(Game.GameEntity item)
        {
            throw new NotImplementedException();
        }

        public void Insert(int index, Game.GameEntity item)
        {
            _entries.Add(item, item);
        }

        public void RemoveAt(int index)
        {
            _entries.Remove(_entries.ElementAt(index).Key);
        }

        public void Clear()
        {
            _entries.Clear();
        }

        public void CopyTo(Game.GameEntity[] array, int arrayIndex)
        {
            throw new NotImplementedException();
        }

        IEnumerator<Game.GameEntity> IEnumerable<Game.GameEntity>.GetEnumerator()
        {
            return _entries.Values.Cast<Game.GameEntity>().ToList().GetEnumerator();
        }

        public IEnumerator GetEnumerator()
        {
            return _entries.Values.GetEnumerator();
        }
    }

    class ModMain : IGnollMod
    {
        public string Name { get { return "FasterEntityProcessing"; } }
        public string Description { get { return "Replaces some of the internal structures for the game update to run faster"; } }

        public string BuiltWithLoaderVersion { get { return "G1.13"; } }

        public int RequireMinPatchVersion { get { return 13; } }

        private static bool _patchesApplied = false;

        public bool IsDefaultEnabled()
        {
            return true;
        }

        public bool NeedsRestartOnToggle()
        {
            // Mac: the Harmony method replacements stay for the session,
            // so toggling requires a restart to fully revert.
            return true;
        }

        public void OnDisable(HookManager hookManager)
        {
            hookManager.InGameHUDInit -= HookManager_InGameHUDInit;
        }

        public void OnEnable(HookManager hookManager)
        {
            // Mac: mUpdateList is retyped to IList<GameEntity> on disk (the
            // GnollRetype step of the ##13 patch). The game methods that were
            // compiled with List-specific IL against that field are replaced
            // here with IList-based equivalents, so a DictionaryList can be
            // swapped in safely.
            if (!_patchesApplied)
            {
                var harmony = new Harmony("com.gnollmods.fasterentityprocessing");
                harmony.PatchAll(typeof(ModMain).Assembly);
                _patchesApplied = true;
            }
            hookManager.InGameHUDInit += HookManager_InGameHUDInit;
        }

        private void HookManager_InGameHUDInit(InGameHUD inGameHUD, Manager manager)
        {
            var entityManager = Game.GnomanEmpire.Instance.EntityManager;
            if (entityManager.mUpdateList.GetType() == typeof(DictionaryList))
            {
                // The entity list has already been patched, move on
                return;
            }

            List<Game.GameEntity> copy = new List<Game.GameEntity>(entityManager.mUpdateList);

            // Replace the main entity collection with our custom implementation
            entityManager.mUpdateList = new DictionaryList();

            foreach (var entity in copy)
            {
                // Copy over all the entities
                entityManager.mUpdateList.Add(entity);
            }

            System.Console.WriteLine(" -- Entity size {0}, list type {1}", entityManager.mUpdateList.Count, entityManager.mUpdateList.GetType());
            // Don't forget to cleanup after yourself
            copy.Clear();
        }
    }

    // ---- IList-safe replacements for game methods that touch mUpdateList ----
    // Bodies mirror the originals (see build/mac-decompiled/Gnomoria/Game/
    // GameEntityManager.cs); the only change is interface dispatch on
    // mUpdateList instead of List-specific calls.

    [HarmonyPatch(typeof(GameEntityManager), nameof(GameEntityManager.Serialize))]
    internal static class Patch_Serialize
    {
        public static bool Prefix(GameEntityManager __instance, BinaryWriter writer)
        {
            writer.Write(__instance.mNextGameObjectID);
            writer.Write(__instance.mActiveList.Count);
            foreach (KeyValuePair<uint, GameEntity> active in __instance.mActiveList)
            {
                writer.Write(active.Value.TypeID());
                active.Value.Serialize(writer);
            }
            writer.Write(__instance.mSpawnList.Count);
            foreach (GameEntity e in __instance.mSpawnList)
                writer.Write(e.ID);
            writer.Write(__instance.mUpdateList.Count);
            foreach (GameEntity e in __instance.mUpdateList)
                writer.Write(e.ID);
            writer.Write(__instance.mUpdateAddList.Count);
            foreach (GameEntity e in __instance.mUpdateAddList)
                writer.Write(e.ID);
            writer.Write(__instance.mUpdateRemoveList.Count);
            foreach (GameEntity e in __instance.mUpdateRemoveList)
                writer.Write(e.ID);
            writer.Write(__instance.mMoveList.Count);
            foreach (GameEntity e in __instance.mMoveList)
                writer.Write(e.ID);
            writer.Write(__instance.mDeleteList.Count);
            foreach (GameEntity e in __instance.mDeleteList)
                writer.Write(e.ID);
            return false;
        }
    }

    [HarmonyPatch(typeof(GameEntityManager), "ProcessUpdateList")]
    internal static class Patch_ProcessUpdateList
    {
        public static bool Prefix(GameEntityManager __instance, float dt)
        {
            foreach (GameEntity e in __instance.mUpdateList)
            {
                if (e.IsValid())
                {
                    e.Update(dt);
                }
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(GameEntityManager), "ProcessUpdateAddList")]
    internal static class Patch_ProcessUpdateAddList
    {
        public static bool Prefix(GameEntityManager __instance)
        {
            foreach (GameEntity e in __instance.mUpdateAddList)
            {
                if (!__instance.mUpdateList.Contains(e))
                {
                    __instance.mUpdateList.Add(e);
                }
            }
            __instance.mUpdateAddList.Clear();
            return false;
        }
    }

    [HarmonyPatch(typeof(GameEntityManager), "ProcessUpdateRemoveList")]
    internal static class Patch_ProcessUpdateRemoveList
    {
        public static bool Prefix(GameEntityManager __instance)
        {
            foreach (GameEntity e in __instance.mUpdateRemoveList)
            {
                __instance.mUpdateList.Remove(e);
            }
            __instance.mUpdateRemoveList.Clear();
            return false;
        }
    }

    [HarmonyPatch(typeof(GameEntityManager), nameof(GameEntityManager.ClearAll))]
    internal static class Patch_ClearAll
    {
        public static bool Prefix(GameEntityManager __instance)
        {
            foreach (KeyValuePair<uint, GameEntity> active in __instance.mActiveList)
            {
                active.Value.PrepareForDeletion(cleanUp: true);
            }
            __instance.mActiveList.Clear();
            __instance.mSpawnList.Clear();
            __instance.mUpdateList.Clear();
            __instance.mUpdateAddList.Clear();
            __instance.mUpdateRemoveList.Clear();
            __instance.mMoveList.Clear();
            __instance.mDeleteList.Clear();
            __instance.mNextGameObjectID = 0u;
            return false;
        }
    }

    [HarmonyPatch(typeof(GameEntityManager), nameof(GameEntityManager.SettleLiquids))]
    internal static class Patch_SettleLiquids
    {
        public static bool Prefix(GameEntityManager __instance)
        {
            float dt = 1f / 30f;
            int num = 501;
            while (num > 500)
            {
                __instance.ProcessSpawnList();
                __instance.ProcessUpdateAddList();
                num = 0;
                foreach (GameEntity e in __instance.mUpdateList)
                {
                    if (e is Liquid)
                    {
                        num++;
                        e.Update(dt);
                    }
                }
                __instance.ProcessMoveList();
                __instance.ProcessUpdateRemoveList();
                __instance.ProcessDeletionList();
            }
            return false;
        }
    }
}
