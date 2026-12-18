using BuildersKit.Content.Tiles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Content.Items;

public class CreatureSensorItem : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<CreatureSensorTile>());
        Item.maxStack = Item.CommonMaxStack;
        Item.value = Item.sellPrice(silver: 5);
    }

    public override void AddRecipes()
    {
        Recipe.Create(Type)
            .AddIngredient(ModContent.ItemType<PlayerNearSensorItem>(), 1)
            .AddIngredient(ItemID.Wire, 5)
            .AddIngredient(ItemID.Lens, 1)
            .AddTile(TileID.TinkerersWorkbench)
            .Register();
    }
}
