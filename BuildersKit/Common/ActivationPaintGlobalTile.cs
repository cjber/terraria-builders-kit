using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Common;

/// <summary>
/// Clears Activation Paint when a painted tile is destroyed. Rendering flips the active/inactive
/// light tint in ActivationPaintSystem's GetFinalLight hooks without changing the tile's actual
/// actuated state.
/// </summary>
public class ActivationPaintGlobalTile : GlobalTile
{
    public override void KillTile(int i, int j, int type, ref bool fail, ref bool effectOnly, ref bool noItem)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || fail || effectOnly)
            return;
        ActivationPaintSystem system = ActivationPaintSystem.Instance;
        if (system == null || !system.IsPainted(i, j))
            return;
        system.SetPaintedLocal(i, j, false);
        if (Main.netMode == NetmodeID.Server)
            BuildersKitMod.SendPaintUpdate(i, j, false);
    }
}
