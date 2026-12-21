using System;
using System.Collections.Generic;
using System.IO;
using BuildersKit.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace BuildersKit.Common;

/// <summary>Server-authoritative registry of ghosted tiles and their original block data.</summary>
public sealed class GhostBlockSystem : ModSystem
{
    readonly Dictionary<Point16, GhostTileData> ghosts = new();
    long worldTick;

    public static GhostBlockSystem Instance { get; private set; } = null!;

    public override void Load()
    {
        Instance = this;
    }

    public override void Unload()
    {
        Instance = null!;
    }

    public override void ClearWorld()
    {
        ghosts.Clear();
        worldTick = 0;
    }

    public override void PostSetupContent()
    {
        int ghostType = ModContent.TileType<GhostBlock>();
        for (int conversion = 0; conversion < BiomeConversionID.Count; conversion++)
        {
            TileLoader.RegisterConversion(ghostType, conversion, (i, j, type, conversionType) =>
            {
                ConvertGhost(i, j, conversionType);
                return false;
            });
        }
    }

    public bool TryGetState(int x, int y, out GhostTileData data)
        => ghosts.TryGetValue(new Point16(x, y), out data);

    public int GhostCount => ghosts.Count;

    public long WorldTick => worldTick;

    public static GhostSettings CurrentSettings()
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null)
            return GhostSettings.Default;
        return GhostSettings.Normalize(config.DurationSeconds, config.RadiusTiles, config.MaxRangeTiles);
    }

    public bool TryGetEarliestExpiry(out long expiresAt)
    {
        bool found = false;
        long earliest = long.MaxValue;
        foreach (var kv in ghosts)
        {
            found = true;
            if (kv.Value.ExpiresAtTick < earliest)
                earliest = kv.Value.ExpiresAtTick;
        }
        expiresAt = found ? earliest : 0;
        return found;
    }

    public int CountWithOriginalType(int originalType)
    {
        int count = 0;
        foreach (var kv in ghosts)
        {
            if (kv.Value.OriginalType == originalType)
                count++;
        }
        return count;
    }

    public override void PostUpdateWorld()
    {
        worldTick++;
        if (Main.netMode == NetmodeID.MultiplayerClient || ghosts.Count == 0)
            return;
        int ghostType = ModContent.TileType<GhostBlock>();
        List<GhostTileData> restored = null!;
        List<GhostTileData> removed = null!;
        foreach (var kv in ghosts)
        {
            GhostTileData data = kv.Value;
            if (!GhostLogic.IsExpired(data.ExpiresAtTick, worldTick))
                continue;
            Tile tile = Main.tile[data.X, data.Y];
            bool occupied = IsTileOccupied(data.X, data.Y);
            RestoreAction action = GhostLogic.DecideRestore(tile.HasTile, tile.TileType, ghostType, data.ExpiresAtTick, worldTick, occupied);
            if (action == RestoreAction.Restore)
            {
                RestoreTile(data);
                (restored ??= new List<GhostTileData>()).Add(data);
            }
            if (action == RestoreAction.Restore || action == RestoreAction.Discard)
                (removed ??= new List<GhostTileData>()).Add(data);
        }
        if (removed == null)
            return;
        for (int i = 0; i < removed.Count; i++)
            ghosts.Remove(new Point16(removed[i].X, removed[i].Y));
        int restoredCount = restored?.Count ?? 0;
        BuildersKitMod.Instance.Logger.Info($"Ghost expiry: restored {restoredCount}, discarded {GhostLogic.DiscardedCount(removed.Count, restoredCount)}; remaining {ghosts.Count}");
        if (Main.netMode == NetmodeID.Server)
        {
            if (restored != null)
            {
                for (int i = 0; i < restored.Count; i++)
                    NetMessage.SendTileSquare(-1, restored[i].X, restored[i].Y);
            }
            BuildersKitMod.BroadcastGhostRemoved(removed);
        }
        else if (restored != null)
        {
            SpawnMorphDust(restored, 14);
        }
    }

    public void ApplyPulse(int centerX, int centerY)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableGhostBlockWand)
            return;
        GhostSettings settings = CurrentSettings();
        int ghostType = ModContent.TileType<GhostBlock>();
        long expiresAt = worldTick + settings.DurationTicks;
        var changed = new List<GhostTileData>();
        foreach (var (x, y) in GhostLogic.TilesInCircle(centerX, centerY, settings.RadiusTiles))
        {
            if (!WorldGen.InWorld(x, y, 1))
                continue;
            Tile tile = Main.tile[x, y];
            var key = new Point16(x, y);
            if (tile.HasTile && tile.TileType == ghostType)
            {
                if (ghosts.TryGetValue(key, out GhostTileData existing))
                {
                    if (!GhostLogic.ShouldRefreshExpiry(existing.ExpiresAtTick, expiresAt))
                        continue;
                    existing.ExpiresAtTick = expiresAt;
                    ghosts[key] = existing;
                    changed.Add(existing);
                }
                continue;
            }
            if (!GhostLogic.IsGhostable(tile.HasTile, Main.tileSolid[tile.TileType], Main.tileSolidTop[tile.TileType], Main.tileFrameImportant[tile.TileType], tile.IsActuated))
                continue;
            if (TileID.Sets.IsAMechanism[tile.TileType])
                continue;
            var data = new GhostTileData
            {
                X = x,
                Y = y,
                OriginalType = tile.TileType,
                FrameX = tile.TileFrameX,
                FrameY = tile.TileFrameY,
                BlockType = (byte)tile.BlockType,
                Paint = tile.TileColor,
                FullBright = tile.IsTileFullbright,
                Invisible = tile.IsTileInvisible,
                ExpiresAtTick = expiresAt
            };
            tile.TileType = (ushort)ghostType;
            tile.BlockType = BlockType.Solid;
            tile.TileColor = PaintID.None;
            tile.IsTileFullbright = false;
            tile.IsTileInvisible = false;
            ghosts[key] = data;
            changed.Add(data);
        }
        if (changed.Count == 0)
            return;
        BuildersKitMod.Instance.Logger.Info($"Ghost pulse: {changed.Count} tiles around ({centerX}, {centerY}), total {ghosts.Count}, expires tick {expiresAt}");
        if (Main.netMode == NetmodeID.Server)
        {
            BuildersKitMod.BroadcastGhostDelta(changed);
            SendTileBounds(changed);
        }
        else
        {
            SpawnMorphDust(changed, 6);
        }
    }

    public int RestorePulse(int centerX, int centerY)
    {
        GhostSettings settings = CurrentSettings();
        int ghostType = ModContent.TileType<GhostBlock>();
        var restored = new List<GhostTileData>();
        var removed = new List<GhostTileData>();
        foreach (var (x, y) in GhostLogic.TilesInCircle(centerX, centerY, settings.RadiusTiles))
        {
            if (!WorldGen.InWorld(x, y, 1))
                continue;
            var key = new Point16(x, y);
            if (!ghosts.TryGetValue(key, out GhostTileData data))
                continue;
            Tile tile = Main.tile[x, y];
            bool occupied = IsTileOccupied(x, y);
            RestoreAction action = GhostLogic.DecideRestore(tile.HasTile, tile.TileType, ghostType, 0, 0, occupied);
            if (action == RestoreAction.Wait)
                continue;
            if (action == RestoreAction.Restore)
            {
                RestoreTile(data);
                restored.Add(data);
            }
            removed.Add(data);
        }
        if (removed.Count == 0)
            return 0;
        for (int i = 0; i < removed.Count; i++)
            ghosts.Remove(new Point16(removed[i].X, removed[i].Y));
        BuildersKitMod.Instance.Logger.Info($"Ghost restore pulse: restored {restored.Count} of {removed.Count} around ({centerX}, {centerY}); remaining {ghosts.Count}");
        if (Main.netMode == NetmodeID.Server)
        {
            if (restored.Count > 0)
                SendTileBounds(restored);
            BuildersKitMod.BroadcastGhostRemoved(removed);
        }
        else if (restored.Count > 0)
        {
            SpawnMorphDust(restored, 14);
        }
        return restored.Count;
    }

    public void ServerHandleCast(int playerIndex, int targetX, int targetY)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableGhostBlockWand)
            return;
        if (!TryGetCastingPlayer(playerIndex, out Player player))
            return;
        GhostSettings settings = CurrentSettings();
        int originX = (int)(player.Center.X / 16f);
        int originY = (int)(player.Center.Y / 16f);
        var (x, y) = GhostLogic.ClampTarget(originX, originY, targetX, targetY, settings.MaxRangeTiles);
        ApplyPulse(x, y);
    }

    public void ServerHandleRestore(int playerIndex, int targetX, int targetY)
    {
        if (!TryGetCastingPlayer(playerIndex, out Player player))
            return;
        GhostSettings settings = CurrentSettings();
        int originX = (int)(player.Center.X / 16f);
        int originY = (int)(player.Center.Y / 16f);
        var (x, y) = GhostLogic.ClampTarget(originX, originY, targetX, targetY, settings.MaxRangeTiles);
        RestorePulse(x, y);
    }

    static bool TryGetCastingPlayer(int playerIndex, out Player player)
    {
        player = null!;
        if (playerIndex < 0 || playerIndex >= Main.maxPlayers)
            return false;
        player = Main.player[playerIndex];
        if (!player.active || player.dead)
            return false;
        int wandType = ModContent.ItemType<BuildersKit.Content.Items.GhostBlockWand>();
        if (player.HeldItem.type == wandType)
            return true;
        for (int i = 0; i < player.inventory.Length; i++)
        {
            if (player.inventory[i].type == wandType)
                return true;
        }
        return false;
    }

    static bool IsTileOccupied(int tileX, int tileY)
    {
        for (int i = 0; i < Main.maxPlayers; i++)
        {
            Player player = Main.player[i];
            if (!player.active || player.dead)
                continue;
            if (GhostLogic.TileOverlapsBox(tileX, tileY, player.position.X, player.position.Y, player.position.X + player.width, player.position.Y + player.height))
                return true;
        }
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (!npc.active || !npc.townNPC)
                continue;
            if (GhostLogic.TileOverlapsBox(tileX, tileY, npc.position.X, npc.position.Y, npc.position.X + npc.width, npc.position.Y + npc.height))
                return true;
        }
        return false;
    }

    public void ServerHandleConverted(BinaryReader reader, int whoAmI)
    {
        GhostTileData incoming = GhostCodec.Read(reader);
        if (!WorldGen.InWorld(incoming.X, incoming.Y, 1))
            return;
        var key = new Point16(incoming.X, incoming.Y);
        if (!ghosts.TryGetValue(key, out GhostTileData existing))
            return;
        Tile tile = Main.tile[incoming.X, incoming.Y];
        if (!tile.HasTile || tile.TileType != ModContent.TileType<GhostBlock>())
            return;
        if (incoming.OriginalType == ModContent.TileType<GhostBlock>())
            return;
        incoming.ExpiresAtTick = existing.ExpiresAtTick;
        ghosts[key] = incoming;
        BuildersKitMod.BroadcastGhostUpdated(new[] { incoming }, whoAmI);
    }

    public void ReceiveDelta(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            GhostTileData data = GhostCodec.Read(reader);
            ghosts[new Point16(data.X, data.Y)] = data;
        }
    }

    public void ReceiveRemoved(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        var removed = new List<GhostTileData>(count);
        for (int i = 0; i < count; i++)
        {
            int x = reader.ReadInt32();
            int y = reader.ReadInt32();
            if (ghosts.TryGetValue(new Point16(x, y), out GhostTileData data))
                removed.Add(data);
            ghosts.Remove(new Point16(x, y));
        }
        if (removed.Count > 0)
            SpawnMorphDust(removed, 14);
    }

    public void ReceiveUpdated(BinaryReader reader)
    {
        int count = reader.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            GhostTileData data = GhostCodec.Read(reader);
            ghosts[new Point16(data.X, data.Y)] = data;
        }
    }

    public void ConvertGhost(int i, int j, int conversionType)
    {
        var key = new Point16(i, j);
        if (!ghosts.TryGetValue(key, out GhostTileData state))
            return;
        int ghostType = ModContent.TileType<GhostBlock>();
        Tile tile = Main.tile[i, j];
        if (!tile.HasTile || tile.TileType != ghostType)
            return;

        // Temporarily expose the original block and run the standard biome conversion on it.
        tile.TileType = state.OriginalType;
        tile.TileFrameX = state.FrameX;
        tile.TileFrameY = state.FrameY;
        tile.BlockType = (BlockType)state.BlockType;
        tile.TileColor = state.Paint;
        tile.IsTileFullbright = state.FullBright;
        tile.IsTileInvisible = state.Invisible;
        WorldGen.Convert(i, j, conversionType, 0, tiles: true, walls: false);

        GhostConversionResult result = GhostLogic.ResolveConversion(
            state,
            tile.HasTile,
            tile.TileType,
            tile.TileFrameX,
            tile.TileFrameY,
            (byte)tile.BlockType,
            tile.TileColor,
            tile.IsTileFullbright,
            tile.IsTileInvisible);
        GhostTileData updated = result.State;

        // Put the ghost tile back on top of the converted original block; it never becomes a hole.
        tile.HasTile = true;
        tile.TileType = (ushort)ghostType;
        tile.TileFrameX = updated.FrameX;
        tile.TileFrameY = updated.FrameY;
        tile.BlockType = BlockType.Solid;
        tile.TileColor = PaintID.None;
        tile.IsTileFullbright = false;
        tile.IsTileInvisible = false;
        if (!result.Changed)
            return;
        ghosts[key] = updated;
        BuildersKitMod.Instance.Logger.Info($"Ghost conversion: ({i}, {j}) original {state.OriginalType} -> {updated.OriginalType} via conversion {conversionType}");
        if (Main.netMode == NetmodeID.Server)
        {
            BuildersKitMod.BroadcastGhostUpdated(new[] { updated });
            NetMessage.SendTileSquare(-1, i, j);
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            BuildersKitMod.SendGhostConverted(updated);
            NetMessage.SendTileSquare(-1, i, j);
        }
    }

    void RestoreTile(GhostTileData data)
    {
        Tile tile = Main.tile[data.X, data.Y];
        tile.HasTile = true;
        tile.TileType = data.OriginalType;
        tile.TileFrameX = data.FrameX;
        tile.TileFrameY = data.FrameY;
        tile.BlockType = (BlockType)data.BlockType;
        tile.TileColor = data.Paint;
        tile.IsTileFullbright = data.FullBright;
        tile.IsTileInvisible = data.Invisible;
    }

    static void SendTileBounds(List<GhostTileData> entries)
    {
        int minX = entries[0].X;
        int minY = entries[0].Y;
        int maxX = minX;
        int maxY = minY;
        for (int i = 1; i < entries.Count; i++)
        {
            minX = Math.Min(minX, entries[i].X);
            minY = Math.Min(minY, entries[i].Y);
            maxX = Math.Max(maxX, entries[i].X);
            maxY = Math.Max(maxY, entries[i].Y);
        }
        NetMessage.SendTileSquare(-1, minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    public static void SpawnMorphDust(IReadOnlyList<GhostTileData> entries, int maxPerTile)
    {
        if (Main.dedServ)
            return;
        float left = Main.screenPosition.X - 64f;
        float top = Main.screenPosition.Y - 64f;
        float right = left + Main.screenWidth + 128f;
        float bottom = top + Main.screenHeight + 128f;
        for (int e = 0; e < entries.Count; e++)
        {
            GhostTileData data = entries[e];
            Vector2 pos = new Vector2(data.X * 16 + 8, data.Y * 16 + 8);
            if (pos.X < left || pos.X > right || pos.Y < top || pos.Y > bottom)
                continue;
            int count = maxPerTile <= 6 ? 1 : 2;
            for (int n = 0; n < count; n++)
            {
                var dust = Dust.NewDustPerfect(pos + new Vector2(Main.rand.Next(-6, 7), Main.rand.Next(-6, 7)), DustID.Ghost, new Vector2((float)(Main.rand.NextDouble() - 0.5) * 0.8f, (float)(-0.2 - Main.rand.NextDouble() * 1.0)), 0, new Color(185, 235, 255), 1.15f);
                dust.noGravity = true;
            }
        }
    }

    public static void SpawnPulseDust(int tileX, int tileY)
    {
        if (Main.dedServ)
            return;
        GhostSettings settings = CurrentSettings();
        Vector2 center = new Vector2(tileX * 16 + 8, tileY * 16 + 8);
        for (int i = 0; i < 28; i++)
        {
            float angle = MathHelper.TwoPi * i / 28f;
            float distance = settings.RadiusTiles * 16f * (0.35f + 0.65f * (float)Main.rand.NextDouble());
            Vector2 pos = center + angle.ToRotationVector2() * distance;
            var dust = Dust.NewDustPerfect(pos, DustID.Ghost, angle.ToRotationVector2() * -0.8f, 0, new Color(185, 235, 255), 1.3f);
            dust.noGravity = true;
        }
    }

    public override void SaveWorldData(TagCompound tag)
    {
        if (ghosts.Count == 0)
            return;
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
            GhostCodec.WriteWorld(writer, worldTick, ghosts.Values);
        tag["ghostData"] = stream.ToArray();
    }

    public override void LoadWorldData(TagCompound tag)
    {
        ghosts.Clear();
        worldTick = 0;
        if (!tag.ContainsKey("ghostData"))
            return;
        try
        {
            using var stream = new MemoryStream(tag.GetByteArray("ghostData"));
            using var reader = new BinaryReader(stream);
            if (!GhostCodec.TryReadWorld(reader, out long savedTick, out List<GhostTileData> tiles))
                return;
            for (int i = 0; i < tiles.Count; i++)
                ghosts[new Point16(tiles[i].X, tiles[i].Y)] = tiles[i];
            worldTick = savedTick;
        }
        catch
        {
            ghosts.Clear();
            worldTick = 0;
        }
    }

    public override void PostWorldLoad()
    {
        if (ghosts.Count == 0)
            return;
        int ghostType = ModContent.TileType<GhostBlock>();
        var stale = new List<GhostTileData>();
        foreach (var kv in ghosts)
        {
            GhostTileData data = kv.Value;
            if (!WorldGen.InWorld(data.X, data.Y, 1))
            {
                stale.Add(data);
                continue;
            }
            Tile tile = Main.tile[data.X, data.Y];
            if (!tile.HasTile || tile.TileType != ghostType)
                stale.Add(data);
        }
        for (int i = 0; i < stale.Count; i++)
            ghosts.Remove(new Point16(stale[i].X, stale[i].Y));
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(worldTick);
        writer.Write(ghosts.Count);
        foreach (var kv in ghosts)
            GhostCodec.Write(writer, kv.Value);
    }

    public override void NetReceive(BinaryReader reader)
    {
        ghosts.Clear();
        worldTick = reader.ReadInt64();
        int count = reader.ReadInt32();
        for (int i = 0; i < count; i++)
        {
            GhostTileData data = GhostCodec.Read(reader);
            ghosts[new Point16(data.X, data.Y)] = data;
        }
    }
}
