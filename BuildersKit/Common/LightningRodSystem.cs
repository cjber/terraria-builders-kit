using System;
using System.Collections.Generic;
using System.IO;
using BuildersKit.Content.Projectiles;
using BuildersKit.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BuildersKit.Common;

public class LightningRodSystem : ModSystem
{
    readonly Dictionary<Point16, int> lastStrikeTicks = new();

    float previousLightning;

    public int Tick { get; private set; }

    public override void AddRecipeGroups()
    {
        RecipeGroup group = new(
            () => Language.GetTextValue("Mods.BuildersKit.RecipeGroups.AnyCopperBar"),
            ItemID.CopperBar,
            ItemID.TinBar);
        RecipeGroup.RegisterGroup(LightningRodRules.CopperBarRecipeGroup, group);
    }

    public override void ClearWorld()
    {
        lastStrikeTicks.Clear();
        Tick = 0;
        previousLightning = 0f;
    }

    public override void PostUpdateEverything()
    {
        Tick++;
        if (Main.dedServ || Main.netMode == NetmodeID.Server || Main.gameMenu)
        {
            previousLightning = 0f;
            return;
        }

        float current = Main.lightning;
        bool newFlash = previousLightning <= 0f && current > 0f;
        previousLightning = current;
        if (!newFlash)
            return;

        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null || !config.EnableLightningRod || !config.AttractNaturalLightning || !Main.IsItStorming)
            return;

        Player player = Main.LocalPlayer;
        if (player == null || !player.active)
            return;

        Point16? rod = FindNearestRodNear(player.Center, LightningRodRules.AttractRangePixels(config.AttractRangeTiles));
        if (rod == null)
            return;
        if (!LightningRodRules.ShouldAttractNaturalLightning(
                config.AttractNaturalLightning,
                Main.IsItStorming,
                HasOpenSky(rod.Value.X, rod.Value.Y),
                0))
            return;
        RequestNaturalStrike(rod.Value, config);
    }

    public bool IsRodTop(Point16 topLeft)
    {
        if (topLeft.X < 0 || topLeft.Y < 0 || topLeft.X >= Main.maxTilesX || topLeft.Y >= Main.maxTilesY)
            return false;
        Tile tile = Main.tile[topLeft.X, topLeft.Y];
        return tile.HasTile
            && tile.TileType == ModContent.TileType<LightningRodTile>()
            && tile.TileFrameX == 0
            && tile.TileFrameY == 0;
    }

    public static bool HasOpenSky(int x, int topTileY)
    {
        if (x < 0 || x >= Main.maxTilesX || topTileY < 0 || topTileY >= Main.maxTilesY)
            return false;
        return LightningRodRules.IsOpenToSky(y => IsSkyBlockingTile(x, y), topTileY);
    }

    static bool IsSkyBlockingTile(int x, int y)
    {
        if (x < 0 || x >= Main.maxTilesX || y < 0 || y >= Main.maxTilesY)
            return false;
        Tile tile = Main.tile[x, y];
        return tile.HasTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType];
    }

    public bool CanStrikeAt(Point16 topLeft, BuildersKitConfig config)
    {
        int last = lastStrikeTicks.TryGetValue(topLeft, out int tick) ? tick : -1;
        return LightningRodRules.CanStrike(Tick, last, config.CooldownTicks);
    }

    public void Forget(Point16 topLeft)
    {
        lastStrikeTicks.Remove(topLeft);
    }

    public static void RequestWireStrike(int tileX, int topTileY)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null || !config.EnableLightningRod || !config.WireTriggersStrike)
            return;
        var system = ModContent.GetInstance<LightningRodSystem>();
        Point16 topLeft = new(tileX, topTileY);
        if (!system.IsRodTop(topLeft))
            return;
        if (!LightningRodRules.ShouldTriggerFromWire(config.WireTriggersStrike, system.Tick, system.LastStrikeAt(topLeft), config.CooldownTicks))
            return;
        system.ExecuteStrike(topLeft, config);
    }

    int LastStrikeAt(Point16 topLeft) => lastStrikeTicks.TryGetValue(topLeft, out int tick) ? tick : -1;

    Point16? FindNearestRodNear(Vector2 center, float rangePixels)
    {
        int tileType = ModContent.TileType<LightningRodTile>();
        int playerTileX = (int)(center.X / 16f);
        int playerTileY = (int)(center.Y / 16f);
        int tileRange = (int)MathF.Ceiling(rangePixels / 16f) + 1;
        int minX = Math.Max(0, playerTileX - tileRange);
        int maxX = Math.Min(Main.maxTilesX - 1, playerTileX + tileRange);
        int minY = Math.Max(0, playerTileY - tileRange);
        int maxY = Math.Min(Main.maxTilesY - 1, playerTileY + tileRange);
        var tops = new List<Point16>();
        var points = new List<RodPoint>();
        for (int x = minX; x <= maxX; x++)
        {
            for (int y = minY; y <= maxY; y++)
            {
                Tile tile = Main.tile[x, y];
                if (!tile.HasTile || tile.TileType != tileType || tile.TileFrameX != 0 || tile.TileFrameY != 0)
                    continue;
                if (!HasOpenSky(x, y))
                    continue;
                tops.Add(new Point16(x, y));
                points.Add(LightningRodRules.RodTopCenter(x, y));
            }
        }
        int index = LightningRodRules.FindNearestRod(center.X, center.Y, points, rangePixels);
        return index < 0 ? null : tops[index];
    }

    void RequestNaturalStrike(Point16 topLeft, BuildersKitConfig config)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = ModContent.GetInstance<BuildersKitMod>().GetPacket();
            packet.Write((byte)BuildersKitMod.MessageType.NaturalStrike);
            packet.Write((short)topLeft.X);
            packet.Write((short)topLeft.Y);
            packet.Send();
            return;
        }
        if (!config.AttractNaturalLightning)
            return;
        if (!LightningRodRules.ShouldAttractNaturalLightning(config.AttractNaturalLightning, Main.IsItStorming, HasOpenSky(topLeft.X, topLeft.Y), 0))
            return;
        if (!IsRodTop(topLeft) || !CanStrikeAt(topLeft, config))
            return;
        ExecuteStrike(topLeft, config);
    }

    public static void HandleNaturalStrike(BinaryReader reader, int whoAmI)
    {
        short x = reader.ReadInt16();
        short y = reader.ReadInt16();
        if (Main.netMode != NetmodeID.Server || whoAmI < 0 || whoAmI >= Main.player.Length)
            return;
        Player player = Main.player[whoAmI];
        if (player == null || !player.active)
            return;
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null || !config.EnableLightningRod)
            return;
        LightningRodSystem system = ModContent.GetInstance<LightningRodSystem>();
        Point16 topLeft = new(x, y);
        if (!system.IsRodTop(topLeft))
            return;
        RodPoint tip = LightningRodRules.RodTopCenter(topLeft.X, topLeft.Y);
        bool senderInRange = LightningRodRules.IsWithinAttractRange(player.Center.X, player.Center.Y, tip.X, tip.Y, config.AttractRangeTiles);
        bool canStrike = system.CanStrikeAt(topLeft, config);
        if (!LightningRodRules.ShouldAcceptRemoteStrike(
                config.AttractNaturalLightning,
                Main.IsItStorming,
                HasOpenSky(topLeft.X, topLeft.Y),
                senderInRange,
                canStrike))
            return;
        system.ExecuteStrike(topLeft, config);
    }

    public void ExecuteStrike(Point16 topLeft, BuildersKitConfig config)
    {
        lastStrikeTicks[topLeft] = Tick;
        RodPoint tip = LightningRodRules.RodTopCenter(topLeft.X, topLeft.Y);
        Vector2 tipPosition = new(tip.X, tip.Y + 2f);
        int seed = Main.rand.Next(1, 100000);
        Projectile.NewProjectile(
            new EntitySource_TileUpdate(topLeft.X, topLeft.Y),
            tipPosition,
            Vector2.Zero,
            ModContent.ProjectileType<LightningBoltProjectile>(),
            0,
            0f,
            Main.myPlayer,
            seed,
            0f);
        ApplyDamage(topLeft, config);
    }

    static void ApplyDamage(Point16 topLeft, BuildersKitConfig config)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        int baseDamage = LightningRodRules.ClampDamage(config.StrikeDamage);
        if (baseDamage <= 0)
            return;
        float radius = LightningRodRules.RadiusPixels(config.StrikeRadiusTiles);
        float knockback = LightningRodRules.ClampKnockback(config.StrikeKnockback);
        int electrifiedTicks = LightningRodRules.ElectrifiedTicksForSeconds(config.ElectrifiedSeconds);
        Vector2 center = new(topLeft.X * LightningRodRules.TileSize + LightningRodRules.TileSize * 0.5f, (topLeft.Y + 2) * LightningRodRules.TileSize);
        for (int n = 0; n < Main.maxNPCs; n++)
        {
            NPC npc = Main.npc[n];
            if (!npc.active || npc.friendly || npc.dontTakeDamage || !npc.CanBeChasedBy())
                continue;
            float cx = Math.Clamp(center.X, npc.position.X, npc.position.X + npc.width);
            float cy = Math.Clamp(center.Y, npc.position.Y, npc.position.Y + npc.height);
            float distance = Vector2.Distance(center, new Vector2(cx, cy));
            int damage = LightningRodRules.DamageAt(distance, radius, baseDamage);
            if (damage <= 0)
                continue;
            int direction = npc.Center.X >= center.X ? 1 : -1;
            npc.SimpleStrikeNPC(damage, direction, crit: false, knockBack: knockback, damageType: DamageClass.Default, damageVariation: false);
            if (npc.active && electrifiedTicks > 0)
                npc.AddBuff(BuffID.Electrified, electrifiedTicks);
        }
    }
}
