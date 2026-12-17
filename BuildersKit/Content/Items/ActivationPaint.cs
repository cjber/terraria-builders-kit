using BuildersKit.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Content.Items;

public class ActivationPaint : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 100;
    }

    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 24;
        Item.maxStack = Item.CommonMaxStack;
        Item.value = PaintBalance.PaintPriceCopper;
        Item.rare = ItemRarityID.White;
    }

    public override void AddRecipes()
    {
        CreateRecipe(PaintBalance.PaintRecipeOutput)
            .AddIngredient(ItemID.BottledWater)
            .AddIngredient(ItemID.Actuator, PaintBalance.PaintRecipeActuators)
            .AddTile(TileID.Bottles)
            .Register();
    }
}
