using BuildersKit.Common;
using BuildersKit.Content.Items;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace BuildersKit.Content.Tiles;

public class PlayerNearSensorTile : ModTile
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
        TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<PlayerNearSensorTileEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);

        AddMapEntry(new Color(70, 190, 170), CreateMapEntryName());
        RegisterItemDrop(ModContent.ItemType<PlayerNearSensorItem>());
    }

    public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak)
    {
        return false;
    }

    public override void KillTile(int i, int j, ref bool fail, ref bool effectOnly, ref bool noItem)
    {
        if (!fail && !effectOnly)
        {
            ModContent.GetInstance<PlayerNearSensorTileEntity>().Kill(i, j);
        }
    }

    public override void HitSwitch(int i, int j)
    {
        SensorRuntime.HitSensorTile(i, j);
    }

    public override void ReplaceTile(int i, int j, int targetType, int targetStyle)
    {
        ModContent.GetInstance<PlayerNearSensorTileEntity>().Kill(i, j);
    }
}
