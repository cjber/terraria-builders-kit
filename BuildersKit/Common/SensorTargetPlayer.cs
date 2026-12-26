using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace BuildersKit.Common;

/// <summary>Stores the local player's hammer target from update time for drawing.</summary>
public class SensorTargetPlayer : ModPlayer
{
    public Point Target { get; private set; }

    public override void PostUpdate()
    {
        if (Player.whoAmI != Main.myPlayer)
        {
            return;
        }
        // PostUpdate runs right after this player's item use, so this is the tile the hammer hits.
        Target = new Point(Terraria.Player.tileTargetX, Terraria.Player.tileTargetY);
    }
}
