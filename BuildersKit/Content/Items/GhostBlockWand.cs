using System.Collections.Generic;
using BuildersKit.Common;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BuildersKit.Content.Items;

public sealed class GhostBlockWand : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 32;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useAnimation = 20;
        Item.useTime = 20;
        Item.autoReuse = false;
        Item.noMelee = true;
        Item.mana = 10;
        Item.UseSound = SoundID.Item43;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver: 60);
    }

    public override bool AltFunctionUse(Player player) => true;

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
            return null;
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableGhostBlockWand)
            return false;
        GhostSettings settings = GhostBlockSystem.CurrentSettings();
        int originX = (int)(player.Center.X / 16f);
        int originY = (int)(player.Center.Y / 16f);
        int targetX = (int)(Main.MouseWorld.X / 16f);
        int targetY = (int)(Main.MouseWorld.Y / 16f);
        var (x, y) = GhostLogic.ClampTarget(originX, originY, targetX, targetY, settings.MaxRangeTiles);
        bool restore = player.altFunctionUse == 2;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            if (restore)
                BuildersKitMod.RequestGhostRestore(x, y);
            else
                BuildersKitMod.RequestGhostCast(x, y);
        }
        else if (restore)
        {
            GhostBlockSystem.Instance?.RestorePulse(x, y);
        }
        else
        {
            GhostBlockSystem.Instance?.ApplyPulse(x, y);
        }
        if (!restore)
            GhostBlockSystem.SpawnPulseDust(x, y);
        return true;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        GhostSettings settings = GhostBlockSystem.CurrentSettings();
        tooltips.Add(new TooltipLine(Mod, "GhostBlockWandStats", Language.GetTextValue("Mods.BuildersKit.Items.GhostBlockWand.Stats", settings.DurationSeconds, settings.RadiusTiles, settings.MaxRangeTiles)));
        GhostBlockSystem system = GhostBlockSystem.Instance;
        if (system != null && system.TryGetEarliestExpiry(out long expiresAt))
        {
            int remaining = GhostLogic.RemainingSeconds(expiresAt, system.WorldTick);
            tooltips.Add(new TooltipLine(Mod, "GhostBlockWandActive", Language.GetTextValue("Mods.BuildersKit.Items.GhostBlockWand.Active", system.GhostCount, GhostLogic.FormatClock(remaining))));
        }
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.StoneBlock, 12)
            .AddIngredient(ItemID.Cobweb, 5)
            .AddIngredient(ItemID.FallenStar)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
