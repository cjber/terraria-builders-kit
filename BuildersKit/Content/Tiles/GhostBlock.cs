using BuildersKit.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Content.Tiles;

public sealed class GhostBlock : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = false;
        Main.tileSolidTop[Type] = false;
        Main.tileBlockLight[Type] = false;
        Main.tileLighted[Type] = false;
        Main.tileCut[Type] = false;
        Main.tileNoAttach[Type] = false;
        Main.tileFrameImportant[Type] = false;
        Main.tileWaterDeath[Type] = false;
        Main.tileLavaDeath[Type] = false;
        TileID.Sets.DrawTileInSolidLayer[Type] = false;
        TileID.Sets.CanBeClearedDuringGeneration[Type] = false;
        DustType = -1;
        HitSound = SoundID.Dig;
        VanillaFallbackOnModDeletion = TileID.Dirt;
        AddMapEntry(new Color(150, 216, 255), CreateMapEntryName());
    }

    public override bool TileFrame(int i, int j, ref bool resetFrame, ref bool noBreak) => false;

    public override bool CanKillTile(int i, int j, ref bool blockDamaged) => false;

    public override bool CanExplode(int i, int j) => false;

    public override bool CanDrop(int i, int j) => false;

    public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
    {
        Tile tile = Main.tile[i, j];
        Vector2 zero = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange, Main.offScreenRange);
        Vector2 position = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y) + zero;
        if (GhostBlockSystem.Instance == null || !GhostBlockSystem.Instance.TryGetState(i, j, out GhostTileData data))
        {
            Texture2D fallback = TextureAssets.Tile[Type].Value;
            spriteBatch.Draw(fallback, position, new Rectangle(0, 0, 16, 16), Color.White * GhostLogic.GhostAlpha, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
            return false;
        }
        if (!TextureAssets.Tile[data.OriginalType].IsLoaded)
            Main.instance.LoadTiles(data.OriginalType);
        Texture2D texture = TextureAssets.Tile[data.OriginalType].Value;
        Color light = Lighting.GetColor(i, j);
        Color tint = Color.Lerp(light, new Color(155, 224, 255, 255), 0.38f);
        tint.A = 255;
        tint *= GhostLogic.GhostAlpha;
        short frameX = tile.TileFrameX;
        short frameY = tile.TileFrameY;
        spriteBatch.Draw(texture, position, new Rectangle(frameX, frameY, 16, 16), tint, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
        return false;
    }
}
