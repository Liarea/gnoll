using System.Collections.Generic;
using MoonSharp.Interpreter;

namespace GnollModLoader.Lua.Proxy.GameDefProxies
{
    internal class MechanismSettingsProxy
    {
        private Game.MechanismSettings _target;

        [MoonSharpHidden]
        public MechanismSettingsProxy(Game.MechanismSettings target)
        {
            this._target = target;
        }
        public HashSet<string> Axles => _target.mAxleIDs;
        public HashSet<string> Switches => _target.mSwitchIDs;
        public HashSet<string> Traps => _target.mTrapIDs;
        public HashSet<string> MechanicalWalls => _target.mMechanicalWallIDs;
        public HashSet<string> Hatches => _target.mHatchIDs;
        public HashSet<string> Pumps => _target.mPumpIDs;
        public HashSet<string> Handcranks => _target.mHandcrankIDs;
        public HashSet<string> SteamEngines => _target.mSteamEngineIDs;
        public HashSet<string> Windmills => _target.mWindmillIDs;
        public Dictionary<string, string> ConstructionIDToMechanismID => _target.mConstructionIDToMechanismID;
        public Dictionary<string, string> MechanismIDToTrapID => _target.mMechanismIDToTrapID;
    }
}
