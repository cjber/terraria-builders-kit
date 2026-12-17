using Terraria.ID;
using Terraria.ModLoader;
using PaintCan = BuildersKit.Content.Items.ActivationPaint;
using PaintBrush = BuildersKit.Content.Items.ActivationPaintbrush;

namespace BuildersKit.Common;

/// <summary>The Painter sells Activation Paint and the Activation Paintbrush alongside vanilla paint tools.</summary>
public class ActivationPaintGlobalNPC : GlobalNPC
{
    public override void ModifyShop(NPCShop shop)
    {
        if (shop.NpcType != NPCID.Painter)
            return;
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableActivationPaint)
            return;
        shop.Add<PaintCan>();
        shop.Add<PaintBrush>();
    }
}
