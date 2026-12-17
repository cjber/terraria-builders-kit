using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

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
}
