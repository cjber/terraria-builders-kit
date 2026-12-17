using BuildersKit.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace BuildersKit.Content.Items;

public class ActivationPaintbrush : ModItem
{
    public override void SetStaticDefaults()
    {
        ItemID.Sets.SortingPriorityPainting[Type] = 94;
        ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 24;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTurn = true;
        Item.useAnimation = 15;
        Item.useTime = 10;
        Item.autoReuse = true;
        Item.noMelee = true;
        Item.value = PaintBalance.BrushPriceCopper;
        Item.rare = ItemRarityID.White;
    }

    public override bool AltFunctionUse(Player player)
    {
        return true;
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer)
            return false;
        BuildersKitConfig config = BuildersKitConfig.Instance;
        if (config != null && !config.EnableActivationPaint)
            return false;

        int x = Player.tileTargetX;
        int y = Player.tileTargetY;
        bool scraping = player.altFunctionUse == 2;
        bool inWorld = PaintRules.InWorld(x, y, Main.maxTilesX, Main.maxTilesY);
        bool hasTile = inWorld && Main.tile[x, y].HasTile;
        bool inRange = inWorld && PaintRules.InPaintRange(
            player.position.X,
            player.position.Y,
            player.width,
            player.height,
            x,
            y,
            Player.tileRangeX,
            Player.tileRangeY,
            Item.tileBoost,
            player.blockRange);
        ActivationPaintSystem system = ActivationPaintSystem.Instance;
        if (system == null)
            return false;
        bool painted = inWorld && system.IsPainted(x, y);

        if (scraping)
        {
            if (!PaintRules.CanScrape(hasTile, inRange, painted))
                return false;
        }
        else
        {
            int paintSlot = FindPaintSlot(player);
            if (!PaintRules.CanApply(hasTile, inRange, painted, paintSlot >= 0))
                return false;
            ConsumePaint(player, paintSlot);
        }

        bool newPainted = !scraping;
        system.SetPaintedLocal(x, y, newPainted);
        if (Main.netMode == NetmodeID.MultiplayerClient)
            BuildersKitMod.SendPaintRequest(x, y, newPainted);

        Vector2 tileCenter = new Vector2(x * 16 + 8, y * 16 + 8);
        Dust.NewDustPerfect(tileCenter, DustID.Paint, Vector2.Zero, 0, PaintDustColor(newPainted), 1.2f);
        SoundEngine.PlaySound(SoundID.Dig, tileCenter);
        return true;
    }

    private static Color PaintDustColor(bool painted)
    {
        return painted ? new Color(160, 110, 255) : new Color(220, 220, 230);
    }

    private static int FindPaintSlot(Player player)
    {
        int paintType = ModContent.ItemType<ActivationPaint>();
        for (int i = 54; i < 58; i++)
        {
            if (player.inventory[i].stack > 0 && player.inventory[i].type == paintType)
                return i;
        }
        for (int i = 0; i < 58; i++)
        {
            if (player.inventory[i].stack > 0 && player.inventory[i].type == paintType)
                return i;
        }
        return -1;
    }

    private static void ConsumePaint(Player player, int slot)
    {
        Item item = player.inventory[slot];
        item.stack--;
        if (item.stack <= 0)
            item.TurnToAir();
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.Paintbrush)
            .AddIngredient(ItemID.Actuator, PaintBalance.BrushRecipeActuators)
            .AddTile(TileID.TinkerersWorkbench)
            .Register();
    }
}
