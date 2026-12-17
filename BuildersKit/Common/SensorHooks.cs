using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Tile_Entities;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Common;

public static class SensorHooks
{
    public static bool OnLogicSensorGetState(On_TELogicSensor.orig_GetState orig, int x, int y, TELogicSensor.LogicCheckType type, TELogicSensor instance)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (type != TELogicSensor.LogicCheckType.PlayerAbove || (config != null && !config.EnableSensorResize))
        {
            return orig(x, y, type, instance);
        }
        byte preset = ModContent.GetInstance<SensorPresetSystem>().GetAbovePreset(x, y);
        return SensorRuntime.AnyPlayerIn(SensorGeometry.PlayerAboveArea(preset, x, y));
    }

    public static void OnLogicSensorKill(On_TELogicSensor.orig_Kill orig, int x, int y)
    {
        orig(x, y);
        ModContent.GetInstance<SensorPresetSystem>().RemoveAbovePreset(x, y);
    }

    public static int OnLogicSensorPlacement(On_TELogicSensor.orig_Hook_AfterPlacement orig, int x, int y, int type, int style, int direction, int alternate)
    {
        int id = orig(x, y, type, style, direction, alternate);
        ModContent.GetInstance<SensorPresetSystem>().RemoveAbovePreset(x, y);
        return id;
    }

    public static void OnMiningTool(On_Player.orig_ItemCheck_UseMiningTools_ActuallyUseMiningTool orig, Player self, Item sItem, out bool canHitWalls, int x, int y)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableSensorResize)
        {
            orig(self, sItem, out canHitWalls, x, y);
            return;
        }
        if (sItem.hammer > 0 && self.whoAmI == Main.myPlayer && !Main.dedServ && WorldGen.InWorld(x, y))
        {
            SensorPresetSystem system = ModContent.GetInstance<SensorPresetSystem>();
            bool reverse = Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift);
            if (system.IsResizableSensor(x, y) && system.RequestCycle(x, y, self.whoAmI, reverse))
            {
                canHitWalls = false;
                self.ApplyItemTime(sItem);
                SoundEngine.PlaySound(SoundID.Tink, new Vector2(x * 16 + 8, y * 16 + 8));
                return;
            }
        }
        orig(self, sItem, out canHitWalls, x, y);
    }
}
