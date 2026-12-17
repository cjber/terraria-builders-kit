using BuildersKit.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace BuildersKit.Content.Tiles;

public class LightningRodTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = true;
        Main.tileLighted[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;

        DustType = DustID.Silver;
        HitSound = SoundID.Tink;
        MinPick = 40;

        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x2);
        TileObjectData.newTile.Width = 1;
        TileObjectData.newTile.Height = LightningRodRules.RodHeightTiles;
        TileObjectData.newTile.Origin = new Point16(0, LightningRodRules.RodHeightTiles - 1);
        TileObjectData.newTile.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide, TileObjectData.newTile.Width, 0);
        TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16, 16 };
        TileObjectData.addTile(Type);

        AddMapEntry(new Color(176, 204, 224), CreateMapEntryName());
    }

    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Tile tile = Framing.GetTileSafely(i, j);
        if (tile.TileFrameY != 0)
            return;
        if (Main.IsItStorming)
        {
            r += 0.32f;
            g += 0.5f;
            b += 0.78f;
        }
        else
        {
            r += 0.14f;
            g += 0.22f;
            b += 0.34f;
        }
    }

    public override void HitWire(int i, int j)
    {
        Tile tile = Framing.GetTileSafely(i, j);
        int topY = LightningRodRules.TopTileY(j, tile.TileFrameY);
        LightningRodSystem.RequestWireStrike(i, topY);
        for (int y = topY; y < topY + LightningRodRules.RodHeightTiles; y++)
            Wiring.SkipWire(i, y);
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
    {
        ModContent.GetInstance<LightningRodSystem>().Forget(new Point16(i, j));
    }
}
