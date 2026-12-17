using System.Collections.Generic;
using BuildersKit.Common;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BuildersKit.Content.Items;

public class Lodebreaker : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
    }

    public override void SetDefaults()
    {
        Item.damage = 40;
        Item.DamageType = DamageClass.Melee;
        Item.width = 32;
        Item.height = 32;
        Item.useTime = 8;
        Item.useAnimation = 8;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.knockBack = 4f;
        Item.value = Item.sellPrice(gold: 4);
        Item.rare = ItemRarityID.LightPurple;
        Item.UseSound = SoundID.Item1;
        Item.autoReuse = true;
        Item.useTurn = true;
        Item.pick = OreExcavation.ToolPickPower;
        Item.tileBoost = 2;
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config == null)
        {
            return;
        }
        string key = config.EnableLodebreaker && config.AutoMine
            ? "Mods.BuildersKit.Items.Lodebreaker.TooltipActive"
            : "Mods.BuildersKit.Items.Lodebreaker.TooltipOff";
        tooltips.Add(new TooltipLine(Mod, "LodebreakerStatus", Language.GetTextValue(key, config.Radius, config.BlocksPerSecond)));
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.HallowedBar, 12)
            .AddIngredient(ItemID.Amethyst, 10)
            .AddTile(TileID.MythrilAnvil)
            .Register();
    }
}
