using BuildersKit.Common;
using BuildersKit.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Content.Items;

public class LightningRod : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 5;
    }

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<LightningRodTile>());
        Item.width = 18;
        Item.height = 38;
        Item.value = Item.sellPrice(silver: 30);
        Item.rare = ItemRarityID.Blue;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.IronBar, 10)
            .AddRecipeGroup(LightningRodRules.CopperBarRecipeGroup, 5)
            .AddTile(TileID.Anvils)
            .Register();
    }
}
