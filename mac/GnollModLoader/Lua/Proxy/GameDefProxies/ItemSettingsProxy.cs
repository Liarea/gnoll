using System.Collections.Generic;
using GameLibrary;
using MoonSharp.Interpreter;

namespace GnollModLoader.Lua.Proxy.GameDefProxies
{
    internal class ItemSettingsProxy
    {
        private Game.ItemSettings _target;

        [MoonSharpHidden]
        public ItemSettingsProxy(Game.ItemSettings target)
        {
            this._target = target;
        }
        public HashSet<string> Armor => _target.Armor;
        public List<string> ArtificialLimbMaterialIDs => _target.ArtificialLimbMaterialIDs;
        public string CorpseItemID { get => _target.mCorpseItemID; set => _target.mCorpseItemID = value; }
        public WeaponDef DefaultWeapon { get => _target.mDefaultWeapon; set => _target.mDefaultWeapon = value; }
        public HashSet<string> Drinks => _target.Drinks;
        public HashSet<string> Food => _target.Food;
        public HashSet<string> Furniture => _target.Furniture;
        public string LimbItemID { get => _target.mLimbItemID; set => _target.mLimbItemID = value; }
        public Dictionary<string, string> StorageIDs => _target.StorageIDs;
        public HashSet<string> TransportContainers => _target.TransportContainers;
        public HashSet<string> Weapons => _target.Weapons;
        public Dictionary<string, WornEquipmentDef> WornEquipment => _target.WornEquipment;
        public Dictionary<string, ToolSettings> Tools => _target.mTools;
        public Dictionary<string, string> ItemIDToPileItemID => _target.mItemIDToPileItemIDs;
        public Dictionary<MaterialType, string> MaterialTypeToItemID => _target.mMaterialTypeToItemID;
        public Dictionary<string, string> ItemIDToAmmoID => _target.mItemIDToAmmoID;
        public Dictionary<string, List<string>> AmmoContainersByAmmoItemID => _target.mAmmoContainersByAmmoItemID;
        public Dictionary<string, string> BodyPartIDToItemID => _target.mBodyPartIDToItemID;
        public Dictionary<string, string> ItemIDToArtificialLimbBodyPartID => _target.mItemIDToArtificialLimbBodyPartID;
    }
}
