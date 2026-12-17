using BuildersKit.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Content.Items;

public class PlayerNearSensorItem : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<PlayerNearSensorTile>());
        Item.maxStack = Item.CommonMaxStack;
        Item.value = Item.sellPrice(silver: 1);
    }

    public override void AddRecipes()
    {
        Recipe.Create(Type)
            .AddIngredient(ItemID.LogicSensor_Above, 1)
            .AddIngredient(ItemID.Wire, 5)
            .AddTile(TileID.TinkerersWorkbench)
            .Register();
    }
}
