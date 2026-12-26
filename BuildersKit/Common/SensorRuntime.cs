using System.Collections.Generic;
using BuildersKit.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Common;

public static class SensorRuntime
{
    private static readonly List<Point16> PendingTrips = new List<Point16>();

    public static void QueueTrip(Point16 position)
    {
        PendingTrips.Add(position);
    }

    public static void FlushTrips()
    {
        if (PendingTrips.Count == 0)
        {
            return;
        }
        // Wiring can remove entities mid-enumeration, so pulses wait until all tile entities updated;
        // PostGlobalUpdate runs on each type's template instance rather than placed entities.
        for (int i = 0; i < PendingTrips.Count; i++)
        {
            Trip(PendingTrips[i].X, PendingTrips[i].Y);
        }
        PendingTrips.Clear();
    }

    public static void Trip(int x, int y)
    {
        if (!WorldGen.InWorld(x, y))
        {
            return;
        }
        Tile tile = Main.tile[x, y];
        if (!tile.HasTile)
        {
            return;
        }
        int tileType = tile.TileType;
        if (tileType != ModContent.TileType<CreatureSensorTile>() && tileType != ModContent.TileType<PlayerNearSensorTile>())
        {
            return;
        }
        Wiring.blockPlayerTeleportationForOneIteration = true;
        Wiring.HitSwitchAndSync(x, y);
        Wiring.blockPlayerTeleportationForOneIteration = false;
    }

    public static void HitSensorTile(int i, int j)
    {
        SoundEngine.PlaySound(SoundID.Mech, new Vector2(i * 16, j * 16));
        Wiring.TripWire(i, j, 1, 1);
    }

    public static List<SensorRect> PlayerHitboxes()
    {
        List<SensorRect> rects = new List<SensorRect>();
        for (int i = 0; i < Main.player.Length; i++)
        {
            Player player = Main.player[i];
            if (player == null || !player.active || player.dead || player.ghost)
            {
                continue;
            }
            Rectangle box = player.getRect();
            rects.Add(new SensorRect(box.X, box.Y, box.Width, box.Height));
        }
        return rects;
    }

    public static bool AnyPlayerIn(SensorRect area)
    {
        return SensorGeometry.AnyIntersects(area, PlayerHitboxes());
    }

    public static bool AnyCreatureIn(SensorRect area, CreatureFilter filter)
    {
        List<CreatureBox> boxes = new List<CreatureBox>();
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (npc == null || !npc.active || npc.life <= 0)
            {
                continue;
            }
            Rectangle box = npc.getRect();
            boxes.Add(new CreatureBox(new SensorRect(box.X, box.Y, box.Width, box.Height), npc.townNPC, npc.friendly, npc.boss, NPCID.Sets.CountsAsCritter[npc.type]));
        }
        return CreatureSensorRules.AnyMatch(area, filter, boxes);
    }
}
