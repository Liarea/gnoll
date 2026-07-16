using System.Collections.Generic;
using Microsoft.Xna.Framework;
using MoonSharp.Interpreter;
using static GameLibrary.TerrainSettings;

namespace GnollModLoader.Lua.Proxy.GameDefProxies
{
    internal class TerrainSettingsProxy
    {
        private Game.TerrainSettings _target;

        [MoonSharpHidden]
        public TerrainSettingsProxy(Game.TerrainSettings target)
        {
            this._target = target;
        }

        public string AirMaterialID { get => _target.mAirMaterialID; set => _target.mAirMaterialID = value; }
        public string BottomLeftBorderID { get => _target.mBottomLeftBorderID; set => _target.mBottomLeftBorderID = value; }
        public string BottomRightBorderID { get => _target.mBottomRightBorderID; set => _target.mBottomRightBorderID = value; }
        public string ClayMaterialID { get => _target.mClayMaterialID; set => _target.mClayMaterialID = value; }
        public Color DarknessIndicatorColor { get => _target.mDarknessIndicatorColor; set => _target.mDarknessIndicatorColor = value; }
        public string DarknessIndicatorSpriteID { get => _target.mDarknessIndicatorSpriteID; set => _target.mDarknessIndicatorSpriteID = value; }
        public string DirtMaterialID { get => _target.mDirtMaterialID; set => _target.mDirtMaterialID = value; }
        public Color HiddenCellColor { get => _target.mHiddenCellColor; set => _target.mHiddenCellColor = value; }
        public string HiddenCellSpriteID { get => _target.mHiddenCellSpriteID; set => _target.mHiddenCellSpriteID = value; }
        public string LavaMaterialID { get => _target.mLavaMaterialID; set => _target.mLavaMaterialID = value; }
        public string LeftBorderID { get => _target.mLeftBorderID; set => _target.mLeftBorderID = value; }
        public string LeftWallBorderID { get => _target.mLeftWallBorderID; set => _target.mLeftWallBorderID = value; }
        public List<GrowthSettings> Minerals => _target.Minerals;
        public string MudMaterialID { get => _target.mMudMaterialID; set => _target.mMudMaterialID = value; }
        public string ObsidianMaterialID { get => _target.mObsidianMaterialID; set => _target.mObsidianMaterialID = value; }
        public List<GrowthSettings> Plants => _target.Plants;
        public string RainMaterialID { get => _target.mRainMaterialID; set => _target.mRainMaterialID = value; }
        public string RightBorderID { get => _target.mRightBorderID; set => _target.mRightBorderID = value; }
        public string RightWallBorderID { get => _target.mRightWallBorderID; set => _target.mRightWallBorderID = value; }
        public List<string> StoneMaterialIDs => _target.StoneMaterialIDs;
        public string TopLeftBorderID { get => _target.mTopLeftBorderID; set => _target.mTopLeftBorderID = value; }
        public string TopLeftWallBorderID { get => _target.mTopLeftWallBorderID; set => _target.mTopLeftWallBorderID = value; }
        public string TopRightBorderID { get => _target.mTopRightBorderID; set => _target.mTopRightBorderID = value; }
        public string TopRightWallBorderID { get => _target.mTopRightWallBorderID; set => _target.mTopRightWallBorderID = value; }
        public List<GrowthSettings> Trees => _target.Trees;
        public string WaterMaterialID { get => _target.mWaterMaterialID; set => _target.mWaterMaterialID = value; }
    }
}
