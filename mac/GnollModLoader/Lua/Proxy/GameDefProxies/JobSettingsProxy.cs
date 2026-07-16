using System.Collections.Generic;
using GameLibrary;
using Microsoft.Xna.Framework;
using MoonSharp.Interpreter;

namespace GnollModLoader.Lua.Proxy.GameDefProxies
{
    internal class JobSettingsProxy
    {
        private Game.JobSettings _target;

        [MoonSharpHidden]
        public JobSettingsProxy(Game.JobSettings target)
        {
            this._target = target;
        }

        public string DefaultJobSkillID { get => _target.mDefaultSkillID; set => _target.mDefaultSkillID = value; }
        public Color HeightIndicatorColor { get => _target.mHeightIndicatorColor; set => _target.mHeightIndicatorColor = value; }
        public Dictionary<JobType, JobSetting> JobSettingPerJobType => _target.mJobSettings;
    }
}
