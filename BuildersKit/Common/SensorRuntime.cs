using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace BuildersKit.Common;

public static class SensorRuntime
{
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
