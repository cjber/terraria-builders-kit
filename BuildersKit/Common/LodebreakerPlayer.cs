using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Common;

/// <summary>While the Lodebreaker is held, mines nearby ore tiles at the configured rate.</summary>
public class LodebreakerPlayer : ModPlayer
{
    private int cooldown;

    public override void PostUpdate()
    {
        if (Main.dedServ || Player.whoAmI != Main.myPlayer)
        {
            return;
        }
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null)
        {
            return;
        }
        int toolType = ModContent.ItemType<BuildersKit.Content.Items.Lodebreaker>();
        bool holdingTool = Player.HeldItem.type == toolType;
        if (!OreExcavation.ShouldAutoMine(config.EnableLodebreaker && config.AutoMine, !Player.dead, Player.CCed, Main.playerInventory, holdingTool))
        {
            cooldown = 0;
            return;
        }
        if (cooldown > 0)
        {
            cooldown--;
            return;
        }
        int centerX = OreExcavation.TileX(Player.Center.X);
        int centerY = OreExcavation.TileY(Player.Center.Y);
        int pickPower = Player.HeldItem.pick;
        TilePos? target = OreExcavation.FindNearestOre(
            centerX,
            centerY,
            config.Radius,
            (x, y) => IsMineableOre(x, y, pickPower, config.MineActuated));
        if (target is null)
        {
            return;
        }
        int x = target.Value.X;
        int y = target.Value.Y;
        Player.PickTile(x, y, pickPower);
        cooldown = OreExcavation.TicksPerBlock(config.BlocksPerSecond) - 1;
        if (Main.netMode != NetmodeID.Server)
        {
            Vector2 tileCenter = new Vector2(x * 16, y * 16);
            for (int i = 0; i < 4; i++)
            {
                Dust.NewDust(tileCenter, 16, 16, DustID.Stone, Main.rand.NextFloat(-1f, 1f), Main.rand.NextFloat(-1.5f, 0.5f), 100, default, 1f);
            }
        }
    }

    private static bool IsMineableOre(int x, int y, int pickPower, bool mineActuated)
    {
        if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY)
        {
            return false;
        }
        Tile tile = Main.tile[x, y];
        if (!tile.HasTile || !TileID.Sets.Ore[tile.TileType])
        {
            return false;
        }
        int requiredPickPower = RequiredPickPower(tile.TileType);
        if (!OreExcavation.CanMineTile(
                hasTile: tile.HasTile,
                isOre: true,
                isActuated: tile.IsActuated,
                mineActuated: mineActuated,
                pickPower: pickPower,
                requiredPickPower: requiredPickPower))
        {
            return false;
        }
        return WorldGen.CanKillTile(x, y);
    }

    private static int RequiredPickPower(int tileType)
    {
        ModTile modTile = TileLoader.GetTile(tileType);
        return modTile?.MinPick ?? 0;
    }
}
