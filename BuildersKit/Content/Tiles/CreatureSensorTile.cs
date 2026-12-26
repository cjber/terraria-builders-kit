using BuildersKit.Common;
using BuildersKit.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace BuildersKit.Content.Tiles;

public class CreatureSensorTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        Main.tileBlockLight[Type] = false;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        Main.tileCut[Type] = false;

        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
        TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.None, 0, 0);
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<CreatureSensorTileEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);

        AddMapEntry(new Color(214, 108, 66), CreateMapEntryName());
        RegisterItemDrop(ModContent.ItemType<CreatureSensorItem>());
    }

    public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak)
    {
        return false;
    }

    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings)
    {
        return true;
    }

    public override void MouseOver(int i, int j)
    {
        Player player = Main.LocalPlayer;
        player.noThrow = 2;
        player.cursorItemIconEnabled = true;
        player.cursorItemIconID = ModContent.ItemType<CreatureSensorItem>();
    }

    public override bool RightClick(int i, int j)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableSensorResize)
        {
            return false;
        }
        ModContent.GetInstance<SensorPresetSystem>().RequestFilterCycle(i, j);
        return true;
    }

    public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
    {
        if (!fail && !effectOnly)
        {
            ModContent.GetInstance<CreatureSensorTileEntity>().Kill(i, j);
        }
    }

    public override void HitSwitch(int i, int j)
    {
        SensorRuntime.HitSensorTile(i, j);
    }

    public override void ReplaceTile(int i, int j, int targetType, int targetStyle)
    {
        ModContent.GetInstance<CreatureSensorTileEntity>().Kill(i, j);
    }
}
