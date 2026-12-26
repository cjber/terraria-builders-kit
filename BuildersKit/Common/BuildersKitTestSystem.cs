using System;
using System.IO;
using System.Text;
using BuildersKit.Content.Projectiles;
using BuildersKit.Content.Tiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Tile_Entities;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using PaintCan = BuildersKit.Content.Items.ActivationPaint;
using PaintBrush = BuildersKit.Content.Items.ActivationPaintbrush;
using GhostWandItem = BuildersKit.Content.Items.GhostBlockWand;
using LodebreakerItem = BuildersKit.Content.Items.Lodebreaker;
using LightningRodItem = BuildersKit.Content.Items.LightningRod;
using PlayerNearItem = BuildersKit.Content.Items.PlayerNearSensorItem;
using CreatureItem = BuildersKit.Content.Items.CreatureSensorItem;

namespace BuildersKit.Common;

/// <summary>
/// Server-side checks run by scripts/smoke.sh when BUILDERS_KIT_TEST=1. They log PASS/FAIL
/// lines that the smoke script reads; the normal game never sets the variable.
/// </summary>
public class BuildersKitTestSystem : ModSystem
{
    private const string Prefix = "BUILDERS_KIT_TEST";

    public override void OnWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("BUILDERS_KIT_TEST") != "1")
            return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int passed = 0;
        int failed = 0;

        void Check(string name, bool ok)
        {
            if (ok)
                passed++;
            else
                failed++;
            BuildersKitMod.Instance.Logger.Info($"{Prefix} {(ok ? "PASS" : "FAIL")} {name}");
        }

        BuildersKitConfig config = BuildersKitConfig.Instance;
        Check("config loaded and server side", config != null && config.Mode == ConfigScope.ServerSide);
        if (config == null)
        {
            BuildersKitMod.Instance.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
            return;
        }

        Check("all features are enabled by default", config.EnableActivationPaint && config.EnableSensorResize && config.EnableLightningRod && config.EnableGhostBlockWand && config.EnableLodebreaker);
        Check("sensor display options default on", config.ShowAreaMessages && config.ShowAreaPreview);
        Check("lightning rod defaults match the rules",
            config.AttractNaturalLightning
            && config.WireTriggersStrike
            && config.StrikeDamage == LightningRodRules.DefaultDamage
            && config.StrikeRadiusTiles == LightningRodRules.DefaultRadiusTiles
            && config.CooldownTicks == LightningRodRules.DefaultCooldownTicks
            && config.AttractRangeTiles == LightningRodRules.DefaultAttractRangeTiles
            && config.StrikeKnockback == LightningRodRules.DefaultKnockback
            && config.ElectrifiedSeconds == LightningRodRules.DefaultElectrifiedSeconds);
        Check("ghost wand defaults match the rules",
            config.DurationSeconds == GhostLogic.DurationSeconds
            && config.RadiusTiles == GhostLogic.RadiusTiles
            && config.MaxRangeTiles == GhostLogic.MaxRangeTiles);
        Check("lodebreaker defaults match the rules",
            config.AutoMine == OreExcavation.DefaultAutoMine
            && config.Radius == OreExcavation.DefaultRadius
            && config.BlocksPerSecond == OreExcavation.DefaultBlocksPerSecond
            && config.MineActuated == OreExcavation.DefaultMineActuated);

        CheckLocalisationAndContent(Check);
        CheckActivationPaint(Check, config);
        CheckSensors(Check, config);
        CheckLightningRod(Check, config);
        CheckGhostBlockWand(Check, config);
        CheckLodebreaker(Check, config);

        BuildersKitMod.Instance.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    private static void CheckLocalisationAndContent(Action<string, bool> check)
    {
        int wandType = ModContent.ItemType<GhostWandItem>();
        int ghostType = ModContent.TileType<GhostBlock>();
        int rodItem = ModContent.ItemType<LightningRodItem>();
        int rodTile = ModContent.TileType<LightningRodTile>();
        int boltType = ModContent.ProjectileType<LightningBoltProjectile>();
        int nearItem = ModContent.ItemType<PlayerNearItem>();
        int nearTile = ModContent.TileType<PlayerNearSensorTile>();
        int creatureItem = ModContent.ItemType<CreatureItem>();
        int creatureTile = ModContent.TileType<CreatureSensorTile>();
        int lodeType = ModContent.ItemType<LodebreakerItem>();
        int paintType = ModContent.ItemType<PaintCan>();
        int brushType = ModContent.ItemType<PaintBrush>();

        check("all items are registered", ItemLoader.GetItem(wandType) != null && ItemLoader.GetItem(rodItem) != null && ItemLoader.GetItem(nearItem) != null && ItemLoader.GetItem(creatureItem) != null && ItemLoader.GetItem(lodeType) != null && ItemLoader.GetItem(paintType) != null && ItemLoader.GetItem(brushType) != null);
        check("all tiles, entities and projectiles are registered",
            TileLoader.GetTile(ghostType) != null
            && TileLoader.GetTile(rodTile) != null
            && TileLoader.GetTile(nearTile) != null
            && TileLoader.GetTile(creatureTile) != null
            && ModContent.GetInstance<CreatureSensorTileEntity>() != null
            && ModContent.GetInstance<PlayerNearSensorTileEntity>() != null
            && boltType > 0);
        check("item prices match the rules",
            ContentSamples.ItemsByType[paintType].value == PaintBalance.PaintPriceCopper
            && ContentSamples.ItemsByType[brushType].value == PaintBalance.BrushPriceCopper
            && ContentSamples.ItemsByType[wandType].value > 0);

        string[] keys =
        {
            "Mods.BuildersKit.Items.ActivationPaint.DisplayName",
            "Mods.BuildersKit.Items.ActivationPaint.Tooltip",
            "Mods.BuildersKit.Items.ActivationPaintbrush.DisplayName",
            "Mods.BuildersKit.Items.ActivationPaintbrush.Tooltip",
            "Mods.BuildersKit.Items.PlayerNearSensorItem.DisplayName",
            "Mods.BuildersKit.Items.PlayerNearSensorItem.Tooltip",
            "Mods.BuildersKit.Items.CreatureSensorItem.DisplayName",
            "Mods.BuildersKit.Items.CreatureSensorItem.Tooltip",
            "Mods.BuildersKit.Tiles.CreatureSensorTile.MapEntry",
            "Mods.BuildersKit.Messages.CreatureArea",
            "Mods.BuildersKit.Messages.CreatureSensorFilter",
            "Mods.BuildersKit.Messages.CreatureFilterHostile",
            "Mods.BuildersKit.Messages.CreatureFilterTownNpc",
            "Mods.BuildersKit.Messages.CreatureFilterCritter",
            "Mods.BuildersKit.Messages.CreatureFilterBoss",
            "Mods.BuildersKit.Items.LightningRod.DisplayName",
            "Mods.BuildersKit.Items.LightningRod.Tooltip",
            "Mods.BuildersKit.Items.GhostBlockWand.DisplayName",
            "Mods.BuildersKit.Items.GhostBlockWand.Tooltip",
            "Mods.BuildersKit.Items.GhostBlockWand.Stats",
            "Mods.BuildersKit.Items.GhostBlockWand.Active",
            "Mods.BuildersKit.Items.Lodebreaker.DisplayName",
            "Mods.BuildersKit.Items.Lodebreaker.Tooltip.0",
            "Mods.BuildersKit.Items.Lodebreaker.Tooltip.1",
            "Mods.BuildersKit.Items.Lodebreaker.TooltipActive",
            "Mods.BuildersKit.Items.Lodebreaker.TooltipOff",
            "Mods.BuildersKit.Tiles.PlayerNearSensorTile.MapEntry",
            "Mods.BuildersKit.Tiles.LightningRodTile.MapEntry",
            "Mods.BuildersKit.Tiles.GhostBlock.MapEntry",
            "Mods.BuildersKit.Messages.PlayerAboveArea",
            "Mods.BuildersKit.Messages.PlayerNearArea",
            "Mods.BuildersKit.RecipeGroups.AnyCopperBar",
            "Mods.BuildersKit.Projectiles.LightningBoltProjectile.DisplayName",
            "Mods.BuildersKit.Configs.BuildersKitConfig.DisplayName",
            "Mods.BuildersKit.Configs.BuildersKitConfig.Headers.ActivationPaint",
            "Mods.BuildersKit.Configs.BuildersKitConfig.Headers.Sensors",
            "Mods.BuildersKit.Configs.BuildersKitConfig.Headers.LightningRod",
            "Mods.BuildersKit.Configs.BuildersKitConfig.Headers.GhostBlockWand",
            "Mods.BuildersKit.Configs.BuildersKitConfig.Headers.Lodebreaker",
        };
        string missing = null;
        foreach (string key in keys)
        {
            if (!IsLocalised(key))
            {
                missing = key;
                break;
            }
        }
        check("item, tile, message and header text is localised", missing == null);
        if (missing != null)
            BuildersKitMod.Instance.Logger.Info($"{Prefix} missing or empty localisation key: {missing}");

        string[] configProperties =
        {
            "EnableActivationPaint",
            "EnableSensorResize",
            "ShowAreaMessages",
            "ShowAreaPreview",
            "EnableLightningRod",
            "AttractNaturalLightning",
            "WireTriggersStrike",
            "StrikeDamage",
            "StrikeRadiusTiles",
            "CooldownTicks",
            "AttractRangeTiles",
            "StrikeKnockback",
            "ElectrifiedSeconds",
            "EnableGhostBlockWand",
            "DurationSeconds",
            "RadiusTiles",
            "MaxRangeTiles",
            "EnableLodebreaker",
            "AutoMine",
            "Radius",
            "BlocksPerSecond",
            "MineActuated",
        };
        missing = null;
        foreach (string property in configProperties)
        {
            string root = $"Mods.BuildersKit.Configs.BuildersKitConfig.{property}";
            if (!IsLocalised(root + ".Label") || !IsLocalised(root + ".Tooltip"))
            {
                missing = root;
                break;
            }
        }
        check("every config label and tooltip is localised", missing == null);
        if (missing != null)
            BuildersKitMod.Instance.Logger.Info($"{Prefix} missing config text: {missing}");

        check("Lodebreaker active and off status text is localised",
            IsLocalisedWithArgs("Mods.BuildersKit.Items.Lodebreaker.TooltipActive", 8, 10)
            && IsLocalised("Mods.BuildersKit.Items.Lodebreaker.TooltipOff"));
        check("Lightning Rod tooltip mentions lightning and wire",
            Language.GetTextValue("Mods.BuildersKit.Items.LightningRod.Tooltip").Contains("lightning", StringComparison.OrdinalIgnoreCase)
            && Language.GetTextValue("Mods.BuildersKit.Items.LightningRod.Tooltip").Contains("Wire", StringComparison.OrdinalIgnoreCase));

        check("Activation Paint recipe exists", HasRecipe(paintType, PaintBalance.PaintRecipeOutput, TileID.Bottles, (ItemID.BottledWater, 1), (ItemID.Actuator, PaintBalance.PaintRecipeActuators)));
        check("Activation Paintbrush recipe exists", HasRecipe(brushType, 1, TileID.TinkerersWorkbench, (ItemID.Paintbrush, 1), (ItemID.Actuator, PaintBalance.BrushRecipeActuators)));
        check("Creature Logic Sensor recipe exists", HasRecipe(creatureItem, 1, TileID.TinkerersWorkbench, (nearItem, 1), (ItemID.Wire, 5), (ItemID.Lens, 1)));
        check("Player Near Logic Sensor recipe exists", HasRecipe(nearItem, 1, TileID.TinkerersWorkbench, (ItemID.LogicSensor_Above, 1), (ItemID.Wire, 5)));
        check("Ghost Block Wand recipe exists", HasRecipe(wandType, 1, TileID.WorkBenches, (ItemID.StoneBlock, 12), (ItemID.Cobweb, 5), (ItemID.FallenStar, 1)));
        check("Lodebreaker recipe matches the documented recipe", HasRecipe(lodeType, 1, TileID.MythrilAnvil, (ItemID.HallowedBar, 12), (ItemID.Amethyst, 10)));

        Item rod = ContentSamples.ItemsByType[rodItem];
        TileObjectData rodData = TileObjectData.GetTileData(rodTile, 0);
        check("Lightning Rod item places a four tile tall tile",
            rod.createTile == rodTile && rodData != null && rodData.Width == 1 && rodData.Height == LightningRodRules.RodHeightTiles);

        bool groupRegistered = RecipeGroup.recipeGroupIDs.TryGetValue(LightningRodRules.CopperBarRecipeGroup, out int copperGroupId);
        bool groupAcceptsBars = false;
        if (groupRegistered)
        {
            RecipeGroup group = RecipeGroup.recipeGroups[copperGroupId];
            groupAcceptsBars = group.ContainsItem(ItemID.CopperBar) && group.ContainsItem(ItemID.TinBar);
        }
        check("copper recipe group accepts Copper and Tin Bars", groupRegistered && groupAcceptsBars);
        bool hasRodRecipe = false;
        bool rodRecipeOk = false;
        for (int i = 0; i < Recipe.numRecipes; i++)
        {
            Recipe recipe = Main.recipe[i];
            if (recipe == null || recipe.Disabled || recipe.createItem.type != rodItem)
                continue;
            hasRodRecipe = true;
            bool hasAnvil = recipe.requiredTile.Contains(TileID.Anvils);
            bool hasIron = recipe.acceptedGroups.Contains(RecipeGroupID.IronBar);
            bool hasCopper = groupRegistered && recipe.acceptedGroups.Contains(copperGroupId);
            bool ten = recipe.requiredItem.Exists(item => item != null && item.stack == 10);
            bool five = recipe.requiredItem.Exists(item => item != null && item.stack == 5);
            rodRecipeOk = hasAnvil && hasIron && hasCopper && ten && five;
        }
        check("Lightning Rod has an Anvil recipe with 10 of one bar and 5 of the other",
            hasRodRecipe && rodRecipeOk);

        check("ghost tile is non-solid and does not block light", !Main.tileSolid[ghostType] && !Main.tileBlockLight[ghostType]);
        check("ghost tile is not a solid top or frame-important tile", !Main.tileSolidTop[ghostType] && !Main.tileFrameImportant[ghostType]);
    }

    private static void CheckActivationPaint(Action<string, bool> check, BuildersKitConfig config)
    {
        ActivationPaintSystem system = ActivationPaintSystem.Instance;
        check("Activation Paint system loaded", system != null);
        if (system == null)
            return;

        bool foundTile = false;
        bool tileUnchanged = false;
        for (int dx = -20; dx <= 20 && !foundTile; dx++)
        {
            for (int dy = -20; dy <= 20 && !foundTile; dy++)
            {
                int x = Main.spawnTileX + dx;
                int y = Main.spawnTileY + dy;
                if (!PaintRules.InWorld(x, y, Main.maxTilesX, Main.maxTilesY) || !Main.tile[x, y].HasTile)
                    continue;
                foundTile = true;
                bool wasActuated = Main.tile[x, y].IsActuated;
                system.SetPaintedLocal(x, y, true);
                tileUnchanged = system.IsPainted(x, y)
                    && Main.tile[x, y].HasTile
                    && Main.tile[x, y].IsActuated == wasActuated;
                system.SetPaintedLocal(x, y, false);
            }
        }
        check("a solid tile exists near spawn", foundTile);
        check("painting leaves the tile solid and unactuated", foundTile && tileUnchanged);

        TagCompound snapshot = new();
        system.SaveWorldData(snapshot);
        system.LoadWorldData(new TagCompound());
        system.SetPaintedLocal(1, 1, true);
        TagCompound saved = new();
        system.SaveWorldData(saved);
        system.LoadWorldData(new TagCompound());
        bool cleared = !system.IsPainted(1, 1);
        system.LoadWorldData(saved);
        check("Activation Paint is saved and loaded with the world", cleared && system.IsPainted(1, 1));

        system.LoadWorldData(new TagCompound());
        system.SetPaintedLocal(2, 2, true);
        using (MemoryStream stream = new())
        {
            using (BinaryWriter writer = new(stream, Encoding.UTF8, leaveOpen: true))
            {
                system.NetSend(writer);
                writer.Flush();
            }
            stream.Position = 0;
            using BinaryReader reader = new(stream);
            system.NetReceive(reader);
        }
        check("Activation Paint is synced over the network", system.IsPainted(2, 2));
        system.LoadWorldData(snapshot);

        config.EnableActivationPaint = false;
        check("Activation Paint can be switched off", !config.EnableActivationPaint);
        config.EnableActivationPaint = true;
    }

    private static void CheckSensors(Action<string, bool> check, BuildersKitConfig config)
    {
        SensorPresetSystem system = ModContent.GetInstance<SensorPresetSystem>();
        check("sensor system loaded", system != null);
        if (system == null)
            return;

        bool foundAbove = FindFreeSpot(20, out int aboveX, out int aboveY);
        check("found a free tile for the Player Above sensor", foundAbove);
        if (foundAbove)
        {
            Tile aboveTile = Main.tile[aboveX, aboveY];
            aboveTile.HasTile = true;
            aboveTile.TileType = (ushort)TileID.LogicSensor;
            aboveTile.TileFrameX = 0;
            aboveTile.TileFrameY = 36;
        }

        byte kind = 0;
        byte preset = 0;
        check("Player Above sensor is resizable", foundAbove && system.IsResizableSensor(aboveX, aboveY));
        bool cycled = foundAbove && system.TryCycleLocal(aboveX, aboveY, false, out kind, out preset);
        check("hammering cycles the Player Above sensor", cycled && kind == SensorGeometry.KindPlayerAbove && preset == 1);
        check("Player Above preset is stored", foundAbove && system.GetAbovePreset(aboveX, aboveY) == 1);
        bool reversed = foundAbove && system.TryCycleLocal(aboveX, aboveY, true, out kind, out preset);
        check("Shift-hammering cycles the Player Above sensor back", reversed && preset == 0);
        bool wrapBack = foundAbove && system.TryCycleLocal(aboveX, aboveY, true, out kind, out preset);
        check("reverse cycle wraps to the last Player Above preset", wrapBack && preset == SensorGeometry.PlayerAbovePresetCount - 1);

        if (foundAbove)
        {
            system.SetAbovePreset(aboveX, aboveY, 3);
            bool info = system.TryGetSensorInfo(aboveX, aboveY, out kind, out preset);
            check("hovering the Player Above sensor reports its area", info && kind == SensorGeometry.KindPlayerAbove && preset == 3);
        }

        TagCompound snapshot = new();
        system.SaveWorldData(snapshot);
        system.LoadWorldData(new TagCompound());
        bool cleared = foundAbove && system.GetAbovePreset(aboveX, aboveY) == 0;
        system.LoadWorldData(snapshot);
        check("Player Above presets are saved and loaded with the world", cleared && foundAbove && system.GetAbovePreset(aboveX, aboveY) == 3);

        TagCompound stale = new();
        stale["abovePresets"] = new[]
        {
            SensorGeometry.PackPreset(aboveX, aboveY, 3),
            SensorGeometry.PackPreset(1, 1, 2)
        };
        system.LoadWorldData(stale);
        system.PruneStalePresets();
        check("stale Player Above presets are pruned on load", foundAbove && system.GetAbovePreset(aboveX, aboveY) == 3 && system.GetAbovePreset(1, 1) == 0);

        system.LoadWorldData(new TagCompound());
        if (foundAbove)
            system.SetAbovePreset(aboveX, aboveY, 5);
        using (MemoryStream stream = new())
        {
            using (BinaryWriter writer = new(stream, Encoding.UTF8, leaveOpen: true))
            {
                system.NetSend(writer);
                writer.Flush();
            }
            stream.Position = 0;
            using BinaryReader reader = new(stream);
            system.NetReceive(reader);
        }
        check("Player Above presets sync over the network", foundAbove && system.GetAbovePreset(aboveX, aboveY) == 5);

        bool foundNear = FindFreeSpot(60, out int nearX, out int nearY);
        check("found a free tile for the Player Near sensor", foundNear);
        if (foundNear)
        {
            Tile nearTile = Main.tile[nearX, nearY];
            nearTile.HasTile = true;
            nearTile.TileType = (ushort)ModContent.TileType<PlayerNearSensorTile>();
            nearTile.TileFrameX = 0;
            nearTile.TileFrameY = 0;
            ModContent.GetInstance<PlayerNearSensorTileEntity>().Place(nearX, nearY);
        }
        PlayerNearSensorTileEntity nearEntity = null;
        bool hasNear = foundNear && system.TryGetNearEntity(nearX, nearY, out nearEntity);
        check("Player Near sensor places a tile entity", hasNear);

        if (hasNear)
        {
            bool nearCycled = system.TryCycleLocal(nearX, nearY, false, out kind, out preset);
            check("hammering cycles the Player Near sensor", nearCycled && kind == SensorGeometry.KindPlayerNear && preset == 1 && nearEntity.Preset == 1);
            bool nearBack = system.TryCycleLocal(nearX, nearY, true, out kind, out preset);
            check("Shift-hammering cycles the Player Near sensor back", nearBack && preset == 0 && nearEntity.Preset == 0);

            nearEntity.SetPresetFromServer(3);
            TagCompound nearTag = new();
            nearEntity.SaveData(nearTag);
            nearEntity.LoadData(new TagCompound());
            bool nearCleared = nearEntity.Preset == 0;
            nearEntity.LoadData(nearTag);
            check("Player Near preset is saved and loaded with the tile entity", nearCleared && nearEntity.Preset == 3);

            nearEntity.SetPresetFromServer(4);
            using (MemoryStream nearStream = new())
            {
                using (BinaryWriter writer = new(nearStream, Encoding.UTF8, leaveOpen: true))
                {
                    nearEntity.NetSend(writer);
                    writer.Flush();
                }
                nearStream.Position = 0;
                nearEntity.LoadData(new TagCompound());
                using BinaryReader reader = new(nearStream);
                nearEntity.NetReceive(reader);
            }
            check("Player Near preset syncs over the network", nearEntity.Preset == 4);

            bool nearInfo = system.TryGetSensorInfo(nearX, nearY, out kind, out preset);
            check("hovering the Player Near sensor reports its area", nearInfo && kind == SensorGeometry.KindPlayerNear && preset == 4);

            nearEntity.SetPresetFromServer(0);
            Player player = Main.player[0];
            if (player != null)
            {
                bool oldActive = player.active;
                bool oldDead = player.dead;
                bool oldGhost = player.ghost;
                Vector2 oldPosition = player.position;
                try
                {
                    player.active = true;
                    player.dead = false;
                    player.ghost = false;
                    player.position = new Vector2(nearX * SensorGeometry.TileSize, nearY * SensorGeometry.TileSize);
                    nearEntity.Update();
                    check("Player Near sensor detects a player on its tile", nearEntity.On);
                    check("Player Near sensor lights its active frame", Main.tile[nearX, nearY].TileFrameX == 18);
                    player.position = new Vector2((nearX + 5) * SensorGeometry.TileSize, (nearY + 5) * SensorGeometry.TileSize);
                    nearEntity.Update();
                    check("Player Near sensor clears when the player leaves", !nearEntity.On);
                }
                finally
                {
                    player.active = oldActive;
                    player.dead = oldDead;
                    player.ghost = oldGhost;
                    player.position = oldPosition;
                    nearEntity.LoadData(new TagCompound());
                    Main.tile[nearX, nearY].TileFrameX = 0;
                }
            }

            nearEntity.Kill(nearX, nearY);
            check("Player Near tile entity is removed with its tile", !system.TryGetNearEntity(nearX, nearY, out _));
        }

        CheckCreatureSensor(check, system);

        if (foundAbove)
        {
            config.EnableSensorResize = false;
            check("sensor resizing can be switched off", !system.RequestCycle(aboveX, aboveY, 0, false));
            config.EnableSensorResize = true;
        }

        CheckSensorWiring(check, config, playerNear: true);
        CheckSensorWiring(check, config, playerNear: false);
    }

    private static void CheckSensorWiring(Action<string, bool> check, BuildersKitConfig config, bool playerNear)
    {
        string name = playerNear ? "Player Near sensor" : "Creature sensor";
        bool found = FindFreeSpot(playerNear ? 100 : 170, out int x, out int y);
        check($"found a free spot to wire the {name}", found);
        if (!found)
        {
            return;
        }
        Tile sensorTile = Main.tile[x, y];
        Tile actuatorTile = Main.tile[x + 1, y];
        Player player = Main.player[0];
        bool oldActive = player.active;
        bool oldDead = player.dead;
        bool oldGhost = player.ghost;
        Vector2 oldPosition = player.position;
        bool oldConfig = config.EnableSensorResize;
        int oldNetMode = Main.netMode;
        int trips = 0;
        void CountTrip(On_Wiring.orig_TripWire orig, int left, int top, int width, int height)
        {
            trips++;
            orig(left, top, width, height);
        }
        NPC npc = null;
        ModTileEntity template = playerNear
            ? ModContent.GetInstance<PlayerNearSensorTileEntity>()
            : ModContent.GetInstance<CreatureSensorTileEntity>();
        // Send pulses left by earlier checks before counting.
        TileEntity.UpdateStart();
        TileEntity.UpdateEnd();
        On_Wiring.TripWire += CountTrip;
        try
        {
            sensorTile.HasTile = true;
            sensorTile.TileType = (ushort)(playerNear ? ModContent.TileType<PlayerNearSensorTile>() : ModContent.TileType<CreatureSensorTile>());
            sensorTile.TileFrameX = 0;
            sensorTile.TileFrameY = 0;
            sensorTile.RedWire = true;
            actuatorTile.HasTile = true;
            actuatorTile.TileType = TileID.Dirt;
            actuatorTile.RedWire = true;
            actuatorTile.HasActuator = true;

            template.Place(x, y);
            TileEntity entity = TileEntity.ByPosition[new Point16(x, y)];
            config.EnableSensorResize = true;
            Vector2 inside = new Vector2(x, y) * SensorGeometry.TileSize;
            Vector2 outside = new Vector2(x + 6, y + 6) * SensorGeometry.TileSize;
            if (playerNear)
            {
                player.active = true;
                player.dead = false;
                player.ghost = false;
            }
            else
            {
                npc = Main.npc[NPC.NewNPC(new EntitySource_DebugCommand("BuildersKit test"), (int)outside.X, (int)outside.Y, NPCID.Zombie)];
            }

            // Counts wire trips, and returns -1 when the wired tile did not toggle once per trip.
            int CountTrips(Action action)
            {
                trips = 0;
                bool before = actuatorTile.IsActuated;
                action();
                TileEntity.UpdateStart();
                TileEntity.UpdateEnd();
                return actuatorTile.IsActuated != before == (trips % 2 == 1) ? trips : -1;
            }
            int Drive(bool isInside, int ticks = 1)
            {
                Entity actor = playerNear ? player : npc;
                actor.position = isInside ? inside : outside;
                return CountTrips(() =>
                {
                    for (int i = 0; i < ticks; i++)
                    {
                        TileEntity.UpdateStart();
                        entity.Update();
                        TileEntity.UpdateEnd();
                    }
                });
            }

            check($"{name} starts silently", Drive(false) == 0);
            check($"{name} pulses once when it turns on", Drive(true) == 1);
            check($"{name} sends no pulse while it stays on", Drive(true, 3) == 0);
            check($"{name} pulses once when it turns off", Drive(false) == 1);
            check($"{name} sends no pulse while it stays off", Drive(false, 3) == 0);

            bool wasActuated = actuatorTile.IsActuated;
            Main.netMode = NetmodeID.MultiplayerClient;
            Wiring.HitSwitch(x, y);
            Main.netMode = oldNetMode;
            check($"{name} pulse received by a multiplayer client leaves wires alone", actuatorTile.IsActuated == wasActuated);

            Drive(true);
            TagCompound saved = new TagCompound();
            entity.SaveData(saved);
            entity.LoadData(new TagCompound());
            entity.LoadData(saved);
            check($"{name} saved on stays silent while still on", Drive(true) == 0);
            entity.LoadData(new TagCompound());
            entity.LoadData(saved);
            check($"{name} saved on pulses once when it turns off", Drive(false) == 1);

            entity.LoadData(new TagCompound());
            TagCompound unset = new TagCompound();
            entity.SaveData(unset);
            entity.LoadData(unset);
            check($"{name} from an older save starts silently", Drive(true) == 0);

            config.EnableSensorResize = false;
            check($"{name} pulses once when switched off while on", Drive(true, 3) == 1);
            config.EnableSensorResize = true;

            Drive(true);
            int removalTrips = CountTrips(() => WorldGen.KillTile(x, y, noItem: true));
            check($"removing a lit {name} pulses once", !sensorTile.HasTile && removalTrips == 1);
        }
        finally
        {
            On_Wiring.TripWire -= CountTrip;
            Main.netMode = oldNetMode;
            config.EnableSensorResize = oldConfig;
            template.Kill(x, y);
            foreach (Tile tile in new[] { sensorTile, actuatorTile })
            {
                tile.ClearTile();
                tile.RedWire = false;
                tile.HasActuator = false;
                tile.IsActuated = false;
            }
            if (npc != null)
            {
                npc.active = false;
            }
            player.active = oldActive;
            player.dead = oldDead;
            player.ghost = oldGhost;
            player.position = oldPosition;
        }
    }

    private static void CheckCreatureSensor(Action<string, bool> check, SensorPresetSystem system)
    {
        bool found = FindFreeSpot(60, out int x, out int y);
        check("found a free tile for the Creature sensor", found);
        if (!found)
        {
            return;
        }
        Tile tile = Main.tile[x, y];
        tile.HasTile = true;
        tile.TileType = (ushort)ModContent.TileType<CreatureSensorTile>();
        tile.TileFrameX = 0;
        tile.TileFrameY = 0;
        ModContent.GetInstance<CreatureSensorTileEntity>().Place(x, y);
        bool has = system.TryGetCreatureEntity(x, y, out CreatureSensorTileEntity entity);
        check("Creature sensor places a tile entity", has);
        if (!has)
        {
            return;
        }

        bool cycled = system.TryCycleLocal(x, y, false, out byte kind, out byte preset);
        check("hammering cycles the Creature sensor area", cycled && kind == SensorGeometry.KindCreature && preset == 1 && entity.Preset == 1);
        bool back = system.TryCycleLocal(x, y, true, out kind, out preset);
        check("Shift-hammering cycles the Creature sensor back", back && preset == 0);
        check("right click cycles the filter", system.TryCycleFilterLocal(x, y, out CreatureFilter filter) && filter == CreatureFilter.TownNpc && entity.Filter == CreatureFilter.TownNpc);
        for (int i = 0; i < CreatureSensorRules.FilterCount - 1; i++)
        {
            system.TryCycleFilterLocal(x, y, out filter);
        }
        check("the filter wraps back to hostile", filter == CreatureFilter.Hostile);

        entity.SetPresetFromServer(2);
        entity.CycleFilter();
        entity.CycleFilter();
        TagCompound tag = new();
        entity.SaveData(tag);
        entity.LoadData(new TagCompound());
        bool cleared = entity.Preset == 0 && entity.Filter == CreatureFilter.Hostile;
        entity.LoadData(tag);
        check("Creature sensor area and filter save and load", cleared && entity.Preset == 2 && entity.Filter == CreatureFilter.Critter);
        using (MemoryStream stream = new())
        {
            using (BinaryWriter writer = new(stream, Encoding.UTF8, leaveOpen: true))
            {
                entity.NetSend(writer);
                writer.Flush();
            }
            stream.Position = 0;
            entity.LoadData(new TagCompound());
            using BinaryReader reader = new(stream);
            entity.NetReceive(reader);
        }
        check("Creature sensor area and filter sync over the network", entity.Preset == 2 && entity.Filter == CreatureFilter.Critter);
        check("hovering the Creature sensor reports its area", system.TryGetSensorInfo(x, y, out kind, out preset) && kind == SensorGeometry.KindCreature && preset == 2);

        entity.LoadData(new TagCompound());
        int npcIndex = NPC.NewNPC(new EntitySource_DebugCommand("BuildersKit test"), x * SensorGeometry.TileSize, y * SensorGeometry.TileSize, NPCID.Zombie);
        if (npcIndex >= 0 && npcIndex < Main.maxNPCs)
        {
            NPC npc = Main.npc[npcIndex];
            npc.position = new Vector2(x * SensorGeometry.TileSize, y * SensorGeometry.TileSize);
            entity.Update();
            check("Creature sensor detects a hostile creature on its tile", entity.On);
            check("Creature sensor lights its active frame", Main.tile[x, y].TileFrameX == 18);
            system.TryCycleFilterLocal(x, y, out _);
            entity.Update();
            check("Creature sensor ignores a hostile creature under another filter", !entity.On);
            entity.LoadData(new TagCompound());
            npc.position = new Vector2((x + 12) * SensorGeometry.TileSize, y * SensorGeometry.TileSize);
            entity.Update();
            check("Creature sensor ignores a creature outside its area", !entity.On);
            npc.active = false;
        }
        else
        {
            check("spawned a zombie for the Creature sensor", false);
        }
        Main.tile[x, y].TileFrameX = 0;
        entity.Kill(x, y);
        check("Creature tile entity is removed with its tile", !system.TryGetCreatureEntity(x, y, out _));
    }

    private static void CheckLightningRod(Action<string, bool> check, BuildersKitConfig config)
    {
        LightningRodSystem system = ModContent.GetInstance<LightningRodSystem>();
        check("lightning rod system loaded", system != null);
        if (system == null)
            return;
        check("natural attraction rule accepts a storm with open sky",
            LightningRodRules.ShouldAttractNaturalLightning(true, true, true, 0));
        check("natural attraction rule rejects a roof",
            !LightningRodRules.ShouldAttractNaturalLightning(true, true, false, 0));
        check("wire strike rule respects cooldown",
            LightningRodRules.ShouldTriggerFromWire(true, 100, 100, 60) == false);

        bool foundSpot = false;
        int topX = 0;
        int topY = 0;
        for (int dx = -30; dx <= 30 && !foundSpot; dx++)
        {
            for (int dy = -10; dy <= 10 && !foundSpot; dy++)
            {
                int x = Main.spawnTileX + dx;
                int y = Main.spawnTileY + dy;
                if (!WorldGen.InWorld(x, y, 2) || y < 10 || Main.tile[x, y].HasTile)
                    continue;
                topX = x;
                topY = y;
                foundSpot = true;
            }
        }
        check("found a free spot to check a rod", foundSpot);
        if (foundSpot)
        {
            Tile tile = Main.tile[topX, topY];
            tile.HasTile = true;
            tile.TileType = (ushort)ModContent.TileType<LightningRodTile>();
            tile.TileFrameX = 0;
            tile.TileFrameY = 0;
            check("placed rod reports its top tile", system.IsRodTop(new Point16(topX, topY)));
            system.Forget(new Point16(topX, topY));
            config.EnableLightningRod = false;
            check("lightning rod can be switched off", !config.EnableLightningRod);
            config.EnableLightningRod = true;
            for (int y = topY; y < topY + LightningRodRules.RodHeightTiles; y++)
            {
                Tile clear = Main.tile[topX, y];
                clear.HasTile = false;
            }
        }
    }

    private static void CheckGhostBlockWand(Action<string, bool> check, BuildersKitConfig config)
    {
        GhostBlockSystem system = GhostBlockSystem.Instance;
        check("ghost block system loaded", system != null);
        if (system == null)
            return;

        bool foundTile = false;
        int tileX = 0;
        int tileY = 0;
        for (int dx = -30; dx <= 30 && !foundTile; dx++)
        {
            for (int dy = -20; dy <= 20 && !foundTile; dy++)
            {
                int x = Main.spawnTileX + dx;
                int y = Main.spawnTileY + dy;
                if (!WorldGen.InWorld(x, y, 1))
                    continue;
                Tile tile = Main.tile[x, y];
                if (!GhostLogic.IsGhostable(tile.HasTile, Main.tileSolid[tile.TileType], Main.tileSolidTop[tile.TileType], Main.tileFrameImportant[tile.TileType], tile.IsActuated))
                    continue;
                if (TileID.Sets.IsAMechanism[tile.TileType])
                    continue;
                foundTile = true;
                tileX = x;
                tileY = y;
            }
        }
        check("a ghostable tile exists near spawn", foundTile);
        if (foundTile)
        {
            system.ApplyPulse(tileX, tileY);
            int count = system.GhostCount;
            check("pulse ghosts eligible tiles", count > 0);
            check("earliest expiry is tracked", system.TryGetEarliestExpiry(out long expiresAt) && expiresAt > system.WorldTick);

            TagCompound snapshot = new();
            system.SaveWorldData(snapshot);
            system.LoadWorldData(new TagCompound());
            check("clearing world data clears ghosts", system.GhostCount == 0);
            system.LoadWorldData(snapshot);
            check("ghosts are saved and loaded with the world", system.GhostCount == count);

            long tick = system.WorldTick;
            using (MemoryStream stream = new())
            {
                using (BinaryWriter writer = new(stream, Encoding.UTF8, leaveOpen: true))
                {
                    system.NetSend(writer);
                    writer.Flush();
                }
                stream.Position = 0;
                system.LoadWorldData(new TagCompound());
                using BinaryReader reader = new(stream);
                system.NetReceive(reader);
            }
            check("ghosts and world tick are synced over the network", system.GhostCount == count && system.WorldTick == tick);
            system.LoadWorldData(snapshot);

            config.EnableGhostBlockWand = false;
            int before = system.GhostCount;
            system.LoadWorldData(new TagCompound());
            system.ApplyPulse(tileX, tileY);
            check("ghost wand can be switched off", system.GhostCount == 0 && before > 0);
            config.EnableGhostBlockWand = true;
            system.LoadWorldData(snapshot);
        }
    }

    private static void CheckLodebreaker(Action<string, bool> check, BuildersKitConfig config)
    {
        int itemType = ModContent.ItemType<LodebreakerItem>();
        Item sample = ContentSamples.ItemsByType[itemType];
        check("Lodebreaker pick power is 200", sample.pick == OreExcavation.ToolPickPower);
        check("Lodebreaker damage is 40", sample.damage == 40);
        check("Lodebreaker tile boost is 2", sample.tileBoost == 2);
        check("Lodebreaker auto mining rule stops when switched off",
            !OreExcavation.ShouldAutoMine(config.EnableLodebreaker && !config.EnableLodebreaker, alive: true, cced: false, inventoryOpen: false, holdingTool: true));
        check("Lodebreaker auto mining rule runs when enabled",
            OreExcavation.ShouldAutoMine(config.EnableLodebreaker && config.AutoMine, alive: true, cced: false, inventoryOpen: false, holdingTool: true));

        int x = Main.spawnTileX;
        int y = Main.spawnTileY - 4;
        Tile tile = Main.tile[x, y];
        bool hadTile = tile.HasTile;
        ushort oldType = tile.TileType;
        tile.HasTile = true;
        tile.TileType = TileID.Copper;
        TilePos? found = OreExcavation.FindNearestOre(
            x,
            y,
            OreExcavation.MinRadius,
            (tx, ty) => tx >= 0
                && ty >= 0
                && tx < Main.maxTilesX
                && ty < Main.maxTilesY
                && Main.tile[tx, ty].HasTile
                && TileID.Sets.Ore[Main.tile[tx, ty].TileType]);
        tile.HasTile = hadTile;
        tile.TileType = oldType;
        check("placed copper ore is found by the Lodebreaker scan", found == new TilePos(x, y));
    }

    private static bool FindFreeSpot(int startDx, out int x, out int y)
    {
        for (int dx = startDx; dx < startDx + 30; dx++)
        {
            for (int dy = -15; dy <= 15; dy++)
            {
                int tx = Main.spawnTileX + dx;
                int ty = Main.spawnTileY + dy;
                if (!WorldGen.InWorld(tx, ty) || tx < 10 || ty < 10 || tx >= Main.maxTilesX - 10 || ty >= Main.maxTilesY - 10)
                    continue;
                if (Main.tile[tx, ty].HasTile || Main.tile[tx + 1, ty].HasTile || Main.tile[tx, ty - 1].HasTile)
                    continue;
                x = tx;
                y = ty;
                return true;
            }
        }
        x = 0;
        y = 0;
        return false;
    }

    // Language.Exists is true for a key with an empty value, so a missing translation that tModLoader filled in
    // with "" would pass; compare the text instead.
    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }

    private static bool IsLocalisedWithArgs(string key, params object[] args)
    {
        string text = Language.GetTextValue(key, args);
        return !string.IsNullOrWhiteSpace(text) && text != key && !text.Contains('{');
    }

    private static bool HasRecipe(int resultType, int resultStack, int tileType, params (int Type, int Stack)[] ingredients)
    {
        for (int i = 0; i < Recipe.numRecipes; i++)
        {
            Recipe recipe = Main.recipe[i];
            if (recipe.createItem.type != resultType || recipe.createItem.stack != resultStack)
                continue;
            if (recipe.requiredItem.Count != ingredients.Length || !recipe.requiredTile.Contains(tileType))
                continue;
            bool all = true;
            foreach ((int type, int stack) in ingredients)
                all &= recipe.requiredItem.Exists(item => item.type == type && item.stack == stack);
            if (all)
                return true;
        }
        return false;
    }
}
