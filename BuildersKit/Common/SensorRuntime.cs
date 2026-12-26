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
    private static readonly Queue<Point16> PendingTrips = new Queue<Point16>();

    public static void QueueTrip(Point16 position)
    {
        PendingTrips.Enqueue(position);
    }

    // Tripping a wire can remove tile entities and must not run inside another trip, so pulses wait until every
    // tile entity has updated. tModLoader calls PostGlobalUpdate only on each type's template, never on placed ones.
    public static void FlushTrips()
    {
        while (PendingTrips.TryDequeue(out Point16 position))
        {
            Trip(position.X, position.Y);
        }
    }

    public static void ClearTrips()
    {
        PendingTrips.Clear();
    }

    private static void Trip(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        bool sensorPresent = tile.HasTile
            && (tile.TileType == ModContent.TileType<CreatureSensorTile>() || tile.TileType == ModContent.TileType<PlayerNearSensorTile>());
        Wiring.blockPlayerTeleportationForOneIteration = true;
        try
        {
            if (sensorPresent)
            {
                Wiring.HitSwitchAndSync(x, y);
            }
            else
            {
                // The sensor was removed while lit: its wire still needs the off pulse.
                Wiring.TripWire(x, y, 1, 1);
            }
        }
        finally
        {
            Wiring.blockPlayerTeleportationForOneIteration = false;
        }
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
