using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.UI;

namespace BuildersKitCapture;

public readonly record struct TilePos(int X, int Y);

/// <summary>
/// Test-only client screenshot helper for scripts/capture.sh. It stages five scenes in a fresh
/// world, drives the real game, and saves the game backbuffer as PNGs. It only runs when
/// BUILDERS_KIT_CAPTURE=1 is set and is never included in the Builder's Kit mod package.
/// </summary>
public class BuildersKitCapture : ModSystem
{
    private const string Prefix = "BUILDERS_KIT_CAPTURE";
    private const string CapturePlayerName = "Capture";

    private static readonly string[] ShotFiles =
    {
        "activation-paint.png",
        "logic-sensors.png",
        "lightning-rod.png",
        "ghost-block-wand.png",
        "lodebreaker.png",
    };

    private readonly List<TilePos> normalOres = new();
    private readonly List<TilePos> keptOres = new();

    private bool active;
    private bool done;
    private string captureDir = "";
    private int shotIndex = -1;
    private int savedCount;
    private int phase;
    private int timer;
    private bool waitingForSave;
    private string pendingFile = "";
    private int baseX;
    private int groundY;
    private Vector2 cameraFocus;
    private bool hasCameraFocus;
    private int rodX;
    private int rodTopY;
    private int nearSensorX;
    private int nearSensorY;
    private bool hasNearSensor;
    private int enemyIndex = -1;
    private Vector2 enemyHome;
    private object config;
    private Type activationPaintSystemType;
    private Type ghostSystemType;
    private Type sensorSystemType;
    private Type lightningSystemType;
    private Type nearEntityType;
    private int activationPaintBrushType;
    private int activationPaintType;
    private int playerNearItemType;
    private int lightningRodItemType;
    private int ghostWandItemType;
    private int lodebreakerItemType;
    private int playerNearTileType;
    private int lightningRodTileType;

    private struct SavedTile
    {
        public bool HasTile;
        public ushort Type;
        public short FrameX;
        public short FrameY;
        public ushort Wall;
        public int WallFrameX;
        public int WallFrameY;
        public byte Liquid;
        public byte LiquidType;
        public bool HasActuator;
        public bool IsActuated;
        public bool RedWire;
        public bool GreenWire;
        public bool BlueWire;
        public bool YellowWire;
        public byte TileColor;
        public bool FullBright;
        public bool Invisible;
        public byte BlockType;
    }

    private readonly Dictionary<(int X, int Y), SavedTile> snapshot = new();
    private int snapLeft;
    private int snapRight;
    private int snapTop;
    private int snapBottom;

    public override void Load()
    {
        active = Environment.GetEnvironmentVariable("BUILDERS_KIT_CAPTURE") == "1";
        if (!active)
        {
            return;
        }
        captureDir = Environment.GetEnvironmentVariable("BUILDERS_KIT_CAPTURE_DIR");
        if (string.IsNullOrEmpty(captureDir))
        {
            captureDir = Path.Combine(Directory.GetCurrentDirectory(), "docs", "screenshots");
        }
        Directory.CreateDirectory(captureDir);
        Main.OnPostDraw += OnPostDraw;
    }

    public override void Unload()
    {
        if (active)
        {
            Main.OnPostDraw -= OnPostDraw;
        }
    }

    public override void PostSetupContent()
    {
        if (!active || Main.dedServ)
        {
            return;
        }
        string players = Main.PlayerPath;
        if (string.IsNullOrEmpty(players))
        {
            players = Path.Combine(Main.SavePath, "Players");
        }
        string path = Path.Combine(players, CapturePlayerName + ".plr");
        if (File.Exists(path))
        {
            return;
        }
        Directory.CreateDirectory(players);
        Player player = new();
        player.name = CapturePlayerName;
        player.difficulty = 0;
        player.statLifeMax = 400;
        player.statLife = 400;
        player.statManaMax = 200;
        player.statMana = 200;
        PlayerFileData.CreateAndSave(player);
        Mod.Logger.Info($"{Prefix} created capture player");
    }

    public override void OnWorldLoad()
    {
        if (!active || Main.dedServ)
        {
            return;
        }
        done = false;
        savedCount = 0;
        shotIndex = -1;
        phase = 0;
        timer = 0;
        waitingForSave = false;
        hasCameraFocus = false;
        baseX = Main.spawnTileX;
        groundY = FindGroundY(baseX);
        TakeSnapshot();
        ResolveContent();
        Mod.Logger.Info($"{Prefix} base=({baseX},{groundY})");
    }

    public override void ModifyScreenPosition()
    {
        if (!active || done || Main.dedServ || Main.gameMenu || !hasCameraFocus)
        {
            return;
        }
        Main.screenPosition = cameraFocus - new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
    }

    public override void PostUpdateEverything()
    {
        if (!active || done || Main.dedServ || Main.gameMenu)
        {
            return;
        }
        Player player = Main.LocalPlayer;
        if (player == null || !player.active)
        {
            return;
        }
        if (shotIndex < 0)
        {
            if (savedCount >= ShotFiles.Length)
            {
                return;
            }
            StartShot(savedCount);
            return;
        }
        ApplyAmbientState();
        ClearFrameClutter();
        timer++;
        switch (shotIndex)
        {
            case 0:
                UpdateStaticShot(50);
                break;
            case 1:
                UpdateStaticShot(55);
                break;
            case 2:
                UpdateLightningShot();
                break;
            case 3:
                UpdateStaticShot(60);
                break;
            default:
                UpdateLodebreakerShot();
                break;
        }
    }

    private void UpdateStaticShot(int frames)
    {
        if (phase == 0 && timer >= frames)
        {
            RequestSave();
        }
    }

    private void UpdateLightningShot()
    {
        if (phase == 0 && timer >= 45)
        {
            InvokeStatic("BuildersKit.Common.LightningRodSystem", "RequestWireStrike", rodX, rodTopY);
            Mod.Logger.Info($"{Prefix} wire strike requested at ({rodX},{rodTopY})");
            phase = 1;
            timer = 0;
            return;
        }
        if (phase == 1 && timer >= 5)
        {
            RequestSave();
        }
    }

    private void UpdateLodebreakerShot()
    {
        if (phase == 0 && timer >= 35)
        {
            phase = 1;
            timer = 0;
            return;
        }
        if (phase != 1)
        {
            return;
        }
        int left = CountOre(normalOres);
        int kept = CountKeptOre(keptOres);
        if (left <= 2)
        {
            if (timer >= 40)
            {
                RequestSave();
            }
            return;
        }
        if (timer > 1800)
        {
            Fail($"lodebreaker scene timed out: normal left {left}, kept {kept}/{keptOres.Count}");
        }
    }

    private void RequestSave()
    {
        waitingForSave = true;
        pendingFile = ShotFiles[shotIndex];
    }

    private void OnPostDraw(GameTime gameTime)
    {
        if (!active || done || Main.dedServ || !waitingForSave)
        {
            return;
        }
        waitingForSave = false;
        string path = Path.Combine(captureDir, pendingFile);
        try
        {
            SaveScreenshot(path);
        }
        catch (Exception exception)
        {
            Fail($"could not save {pendingFile}: {exception}");
            return;
        }
        Mod.Logger.Info($"{Prefix} SAVED {pendingFile}");
        savedCount++;
        shotIndex = -1;
        phase = 0;
        timer = 0;
        if (savedCount >= ShotFiles.Length)
        {
            done = true;
            Mod.Logger.Info($"{Prefix} DONE");
            Main.instance.Exit();
        }
    }

    private void StartShot(int index)
    {
        shotIndex = index;
        phase = 0;
        timer = 0;
        waitingForSave = false;
        normalOres.Clear();
        keptOres.Clear();
        CleanupPreviousShot();
        RestoreSnapshot();
        KillAllEntities();
        Main.chatMonitor.Clear();
        Main.StopRain();
        for (int i = 0; i < Main.combatText.Length; i++)
        {
            Main.combatText[i].active = false;
        }
        InGameNotificationsTracker.Clear();
        Main.playerInventory = false;
        Main.HoverItem = new Item();
        Main.hoverItemName = "";
        Main.mouseText = false;
        Main.mouseX = 5;
        Main.mouseY = Main.screenHeight - 5;
        PlayerInput.MouseX = Main.mouseX;
        PlayerInput.MouseY = Main.mouseY;

        if (config == null)
        {
            config = GetConfig();
            if (config == null)
            {
                Fail("BuildersKit config not found");
                return;
            }
        }
        SetConfigDefaults();

        Player player = Main.LocalPlayer;
        ClearPlayer(player);
        PreparePlayer(player, index);

        switch (index)
        {
            case 0:
                StageActivationPaint(player);
                break;
            case 1:
                StageSensors(player);
                break;
            case 2:
                SetupLightning(player);
                break;
            case 3:
                StageGhost(player);
                break;
            default:
                StageLodebreaker(player);
                break;
        }
        hasCameraFocus = true;
        Lighting.Clear();
        Mod.Logger.Info($"{Prefix} STAGED {ShotFiles[index]}, ghosts={GhostCount()}");
    }

    private void CleanupPreviousShot()
    {
        if (hasNearSensor && nearEntityType != null)
        {
            object entity = GetContentInstance(nearEntityType);
            try
            {
                entity?.GetType().GetMethod("Kill", new[] { typeof(int), typeof(int) })?.Invoke(entity, new object[] { nearSensorX, nearSensorY });
            }
            catch (Exception exception)
            {
                Mod.Logger.Warn($"{Prefix} could not clean up near sensor entity: {exception.Message}");
            }
        }
        hasNearSensor = false;
        enemyIndex = -1;
        foreach (string typeName in new[]
        {
            "BuildersKit.Common.ActivationPaintSystem",
            "BuildersKit.Common.SensorPresetSystem",
            "BuildersKit.Common.LightningRodSystem",
            "BuildersKit.Common.GhostBlockSystem",
        })
        {
            object system = GetSystem(typeName);
            try
            {
                system?.GetType().GetMethod("ClearWorld", BindingFlags.Public | BindingFlags.Instance)?.Invoke(system, null);
            }
            catch (Exception exception)
            {
                Mod.Logger.Warn($"{Prefix} could not clear {typeName}: {exception.Message}");
            }
        }
    }

    private void KillAllEntities()
    {
        for (int i = 0; i < Main.npc.Length; i++)
        {
            if (Main.npc[i].active)
            {
                Main.npc[i].active = false;
            }
        }
        for (int i = 0; i < Main.item.Length; i++)
        {
            if (Main.item[i].active)
            {
                Main.item[i].active = false;
            }
        }
        for (int i = 0; i < Main.projectile.Length; i++)
        {
            if (Main.projectile[i].active)
            {
                Main.projectile[i].active = false;
            }
        }
        for (int i = 0; i < Main.popupText.Length; i++)
        {
            Main.popupText[i].active = false;
        }
    }

    private void ClearFrameClutter()
    {
        InGameNotificationsTracker.Clear();
        if (shotIndex != 1)
        {
            Main.chatMonitor.Clear();
        }
        if (shotIndex != 2)
        {
            for (int i = 0; i < Main.combatText.Length; i++)
            {
                Main.combatText[i].active = false;
            }
        }
        for (int i = 0; i < Main.item.Length; i++)
        {
            if (Main.item[i].active)
            {
                Main.item[i].active = false;
            }
        }
        for (int i = 0; i < Main.npc.Length; i++)
        {
            if (!Main.npc[i].active)
            {
                continue;
            }
            if (shotIndex == 2 && i == enemyIndex)
            {
                continue;
            }
            Main.npc[i].active = false;
        }
        if (shotIndex != 2)
        {
            for (int i = 0; i < Main.popupText.Length; i++)
            {
                Main.popupText[i].active = false;
            }
        }
    }

    private void TakeSnapshot()
    {
        snapLeft = Math.Max(1, baseX - 28);
        snapRight = Math.Min(Main.maxTilesX - 2, baseX + 28);
        snapTop = Math.Max(1, groundY - 30);
        snapBottom = Math.Min(Main.maxTilesY - 2, groundY + 16);
        snapshot.Clear();
        for (int x = snapLeft; x <= snapRight; x++)
        {
            for (int y = snapTop; y <= snapBottom; y++)
            {
                Tile tile = Main.tile[x, y];
                snapshot[(x, y)] = new SavedTile
                {
                    HasTile = tile.HasTile,
                    Type = tile.TileType,
                    FrameX = tile.TileFrameX,
                    FrameY = tile.TileFrameY,
                    Wall = tile.WallType,
                    WallFrameX = tile.WallFrameX,
                    WallFrameY = tile.WallFrameY,
                    Liquid = tile.LiquidAmount,
                    LiquidType = (byte)tile.LiquidType,
                    HasActuator = tile.HasActuator,
                    IsActuated = tile.IsActuated,
                    RedWire = tile.RedWire,
                    GreenWire = tile.GreenWire,
                    BlueWire = tile.BlueWire,
                    YellowWire = tile.YellowWire,
                    TileColor = tile.TileColor,
                    FullBright = tile.IsTileFullbright,
                    Invisible = tile.IsTileInvisible,
                    BlockType = (byte)tile.BlockType,
                };
            }
        }
    }

    private void RestoreSnapshot()
    {
        foreach (KeyValuePair<(int X, int Y), SavedTile> pair in snapshot)
        {
            Tile tile = Main.tile[pair.Key.X, pair.Key.Y];
            SavedTile saved = pair.Value;
            tile.HasTile = saved.HasTile;
            tile.TileType = saved.Type;
            tile.TileFrameX = saved.FrameX;
            tile.TileFrameY = saved.FrameY;
            tile.WallType = saved.Wall;
            tile.WallFrameX = saved.WallFrameX;
            tile.WallFrameY = saved.WallFrameY;
            tile.LiquidAmount = saved.Liquid;
            tile.LiquidType = saved.LiquidType;
            tile.HasActuator = saved.HasActuator;
            tile.IsActuated = saved.IsActuated;
            tile.RedWire = saved.RedWire;
            tile.GreenWire = saved.GreenWire;
            tile.BlueWire = saved.BlueWire;
            tile.YellowWire = saved.YellowWire;
            tile.TileColor = saved.TileColor;
            tile.IsTileFullbright = saved.FullBright;
            tile.IsTileInvisible = saved.Invisible;
            tile.BlockType = (BlockType)saved.BlockType;
        }
    }

    private void ResolveContent()
    {
        activationPaintSystemType = FindType("BuildersKit.Common.ActivationPaintSystem");
        ghostSystemType = FindType("BuildersKit.Common.GhostBlockSystem");
        sensorSystemType = FindType("BuildersKit.Common.SensorPresetSystem");
        lightningSystemType = FindType("BuildersKit.Common.LightningRodSystem");
        nearEntityType = FindType("BuildersKit.Content.Tiles.PlayerNearSensorTileEntity");
        activationPaintBrushType = ModContent.Find<ModItem>("BuildersKit", "ActivationPaintbrush").Type;
        activationPaintType = ModContent.Find<ModItem>("BuildersKit", "ActivationPaint").Type;
        playerNearItemType = ModContent.Find<ModItem>("BuildersKit", "PlayerNearSensorItem").Type;
        lightningRodItemType = ModContent.Find<ModItem>("BuildersKit", "LightningRod").Type;
        ghostWandItemType = ModContent.Find<ModItem>("BuildersKit", "GhostBlockWand").Type;
        lodebreakerItemType = ModContent.Find<ModItem>("BuildersKit", "Lodebreaker").Type;
        playerNearTileType = ModContent.Find<ModTile>("BuildersKit", "PlayerNearSensorTile").Type;
        lightningRodTileType = ModContent.Find<ModTile>("BuildersKit", "LightningRodTile").Type;
    }

    private static Type FindType(string fullName)
    {
        return AppDomain.CurrentDomain.GetAssemblies()
            .Select(assembly => assembly.GetType(fullName, throwOnError: false))
            .FirstOrDefault(type => type != null);
    }

    private static object GetConfig()
    {
        Type type = FindType("BuildersKit.Common.BuildersKitConfig");
        PropertyInfo instance = type?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
        return instance?.GetValue(null);
    }

    private static object GetContentInstance(Type type)
    {
        MethodInfo method = typeof(ModContent)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .First(m => m.Name == "GetInstance" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
            .MakeGenericMethod(type);
        return method.Invoke(null, null);
    }

    private static object GetSystem(string typeName)
    {
        Type type = FindType(typeName);
        if (type == null)
        {
            return null;
        }
        PropertyInfo instance = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
        if (instance != null)
        {
            return instance.GetValue(null);
        }
        return GetContentInstance(type);
    }

    private static object Invoke(object target, string method, params object[] args)
    {
        return target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance)?.Invoke(target, args);
    }

    private static object InvokeStatic(string typeName, string method, params object[] args)
    {
        Type type = FindType(typeName);
        return type?.GetMethod(method, BindingFlags.Public | BindingFlags.Static)?.Invoke(null, args);
    }

    private void SetConfigDefaults()
    {
        SetConfig("EnableActivationPaint", true);
        SetConfig("EnableSensorResize", true);
        SetConfig("ShowAreaMessages", true);
        SetConfig("ShowAreaPreview", true);
        SetConfig("EnableLightningRod", true);
        SetConfig("AttractNaturalLightning", true);
        SetConfig("WireTriggersStrike", true);
        SetConfig("StrikeDamage", 100);
        SetConfig("StrikeRadiusTiles", 8);
        SetConfig("CooldownTicks", 60);
        SetConfig("AttractRangeTiles", 60);
        SetConfig("StrikeKnockback", 4);
        SetConfig("ElectrifiedSeconds", 4);
        SetConfig("EnableGhostBlockWand", true);
        SetConfig("DurationSeconds", 180);
        SetConfig("RadiusTiles", 6);
        SetConfig("MaxRangeTiles", 30);
        SetConfig("EnableLodebreaker", true);
        SetConfig("AutoMine", true);
        SetConfig("Radius", 8);
        SetConfig("BlocksPerSecond", 10);
        SetConfig("MineActuated", false);
    }

    private void SetConfig(string property, object value)
    {
        config?.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance)?.SetValue(config, value);
    }

    private static int FindGroundY(int x)
    {
        int start = Math.Clamp(Main.spawnTileY - 30, 20, Main.maxTilesY - 80);
        for (int y = start; y < Main.maxTilesY - 30; y++)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile)
            {
                continue;
            }
            if (Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
            {
                return y;
            }
        }
        return Math.Clamp(Main.spawnTileY, 60, Main.maxTilesY - 60);
    }

    private int TopSolidY(int x)
    {
        for (int y = Math.Max(5, groundY - 18); y < groundY + 20; y++)
        {
            Tile tile = Main.tile[x, y];
            if (tile.HasTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
            {
                return y;
            }
        }
        return groundY;
    }

    private void ClearTile(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = false;
        tile.TileType = TileID.Dirt;
        tile.TileFrameX = 0;
        tile.TileFrameY = 0;
        tile.WallType = WallID.None;
        tile.WallFrameX = 0;
        tile.WallFrameY = 0;
        tile.LiquidAmount = 0;
        tile.LiquidType = LiquidID.Water;
        tile.HasActuator = false;
        tile.IsActuated = false;
        tile.RedWire = false;
        tile.GreenWire = false;
        tile.BlueWire = false;
        tile.YellowWire = false;
        tile.TileColor = PaintID.None;
        tile.IsTileFullbright = false;
        tile.IsTileInvisible = false;
    }

    private static void SetTile(int x, int y, int type)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = true;
        tile.TileType = (ushort)type;
        tile.TileFrameX = 0;
        tile.TileFrameY = 0;
        tile.HasActuator = false;
        tile.IsActuated = false;
        tile.LiquidAmount = 0;
        tile.RedWire = false;
        tile.GreenWire = false;
        tile.BlueWire = false;
        tile.YellowWire = false;
    }

    private void BuildPad(int left, int right)
    {
        for (int x = left; x <= right; x++)
        {
            for (int y = Math.Max(2, groundY - 16); y < groundY; y++)
            {
                ClearTile(x, y);
            }
            SetTile(x, groundY, TileID.Grass);
            SetTile(x, groundY + 1, TileID.Dirt);
            SetTile(x, groundY + 2, TileID.Dirt);
            SetTile(x, groundY + 3, TileID.Dirt);
            for (int y = groundY + 4; y <= groundY + 8; y++)
            {
                SetTile(x, y, TileID.Stone);
            }
        }
        FrameArea(left, groundY - 16, right, groundY + 8);
    }

    private void FrameArea(int left, int top, int right, int bottom)
    {
        for (int x = left; x <= right; x++)
        {
            for (int y = top; y <= bottom; y++)
            {
                if (x >= 0 && y >= 0 && x < Main.maxTilesX && y < Main.maxTilesY && Main.tile[x, y].HasTile)
                {
                    WorldGen.SquareTileFrame(x, y, true);
                }
            }
        }
    }

    private void StageActivationPaint(Player player)
    {
        BuildPad(baseX - 9, baseX + 11);
        int postLeft = baseX - 5;
        int postRight = baseX + 7;
        for (int y = groundY - 1; y >= groundY - 7; y--)
        {
            SetTile(postLeft, y, TileID.WoodBlock);
            SetTile(postRight, y, TileID.WoodBlock);
        }
        for (int x = postLeft; x <= postRight; x++)
        {
            SetTile(x, groundY - 7, TileID.WoodBlock);
        }

        int panelLeft = baseX;
        int panelRight = baseX + 3;
        for (int x = panelLeft; x <= panelRight; x++)
        {
            for (int y = groundY - 3; y <= groundY - 1; y++)
            {
                SetTile(x, y, TileID.GoldBrick);
            }
        }
        for (int y = groundY - 3; y <= groundY - 1; y++)
        {
            for (int col = 0; col < 4; col++)
            {
                int x = panelLeft + col;
                Tile tile = Main.tile[x, y];
                if (col >= 2)
                {
                    tile.HasActuator = true;
                    tile.IsActuated = true;
                }
            }
        }
        object paintSystem = GetSystem("BuildersKit.Common.ActivationPaintSystem");
        for (int y = groundY - 3; y <= groundY - 1; y++)
        {
            Invoke(paintSystem, "SetPaintedLocal", panelLeft + 1, y, true);
            Invoke(paintSystem, "SetPaintedLocal", panelLeft + 3, y, true);
        }

        TryPlaceObject(baseX - 4, groundY - 1, TileID.Torches);
        TryPlaceObject(baseX + 6, groundY - 1, TileID.WorkBenches);
        TryPlaceObject(baseX + 4, groundY - 4, TileID.Torches);
        FrameArea(baseX - 9, groundY - 10, baseX + 11, groundY);
        player.position = new Vector2((baseX - 3) * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        player.inventory[0].SetDefaults(activationPaintBrushType);
        player.inventory[0].stack = 1;
        player.inventory[1].SetDefaults(activationPaintType);
        player.inventory[1].stack = 50;
        cameraFocus = new Vector2((baseX + 1f) * 16f, (groundY - 5f) * 16f);
    }

    private void StageSensors(Player player)
    {
        BuildPad(baseX - 11, baseX + 13);
        for (int x = baseX - 7; x <= baseX + 9; x++)
        {
            for (int y = groundY - 9; y < groundY; y++)
            {
                Tile tile = Main.tile[x, y];
                tile.WallType = WallID.Wood;
            }
        }
        for (int y = groundY - 1; y >= groundY - 8; y--)
        {
            SetTile(baseX - 7, y, TileID.WoodBlock);
            SetTile(baseX + 9, y, TileID.WoodBlock);
        }
        for (int x = baseX - 7; x <= baseX + 9; x++)
        {
            SetTile(x, groundY - 8, TileID.WoodBlock);
        }

        int aboveX = baseX - 3;
        int aboveY = groundY - 1;
        Tile above = Main.tile[aboveX, aboveY];
        above.HasTile = true;
        above.TileType = (ushort)TileID.LogicSensor;
        above.TileFrameX = 0;
        above.TileFrameY = 36;

        int nearX = baseX + 5;
        int nearY = groundY - 1;
        Tile near = Main.tile[nearX, nearY];
        near.HasTile = true;
        near.TileType = (ushort)playerNearTileType;
        near.TileFrameX = 0;
        near.TileFrameY = 0;
        object entity = GetContentInstance(nearEntityType);
        try
        {
            entity?.GetType().GetMethod("Place", new[] { typeof(int), typeof(int) })?.Invoke(entity, new object[] { nearX, nearY });
        }
        catch (Exception exception)
        {
            Mod.Logger.Warn($"{Prefix} could not place near sensor entity: {exception.Message}");
        }
        nearSensorX = nearX;
        nearSensorY = nearY;
        hasNearSensor = true;
        if (TileEntity.ByPosition.TryGetValue(new Point16(nearX, nearY), out TileEntity placed))
        {
            Invoke(placed, "SetPresetFromServer", (byte)1);
        }
        else
        {
            Mod.Logger.Warn($"{Prefix} near sensor entity was not placed");
        }

        for (int x = baseX - 6; x <= baseX + 8; x++)
        {
            Tile wire = Main.tile[x, groundY];
            wire.RedWire = true;
        }
        above.RedWire = true;
        near.RedWire = true;

        object sensorSystem = GetSystem("BuildersKit.Common.SensorPresetSystem");
        Invoke(sensorSystem, "RequestCycle", aboveX, aboveY, 0, false);
        Invoke(sensorSystem, "RequestCycle", nearX, nearY, 0, false);

        TryPlaceObject(baseX - 5, groundY - 5, TileID.Torches);
        TryPlaceObject(baseX + 7, groundY - 5, TileID.Torches);
        TryPlaceObject(baseX + 1, groundY - 1, TileID.WorkBenches);
        FrameArea(baseX - 11, groundY - 12, baseX + 13, groundY);
        player.position = new Vector2((baseX + 3) * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        player.inventory[0].SetDefaults(ItemID.IronHammer);
        player.inventory[0].stack = 1;
        player.inventory[1].SetDefaults(playerNearItemType);
        player.inventory[1].stack = 5;
        player.selectedItem = 0;
        cameraFocus = new Vector2(aboveX * 16f + 8f, (groundY - 7f) * 16f);
    }

    private void SetupLightning(Player player)
    {
        BuildPad(baseX - 13, baseX + 15);
        int hillCenter = baseX + 3;
        for (int x = baseX - 4; x <= baseX + 11; x++)
        {
            int height = Math.Max(0, 4 - Math.Abs(x - hillCenter));
            for (int y = groundY - height; y < groundY; y++)
            {
                int type = TileID.Stone;
                if (y == groundY - height)
                {
                    type = TileID.Grass;
                }
                else if (y >= groundY - 2)
                {
                    type = TileID.Dirt;
                }
                SetTile(x, y, type);
            }
        }
        rodX = hillCenter;
        int surfaceY = groundY - 4;
        rodTopY = surfaceY - 4;
        for (int i = 0; i < 4; i++)
        {
            Tile tile = Main.tile[rodX, rodTopY + i];
            tile.HasTile = true;
            tile.TileType = (ushort)lightningRodTileType;
            tile.TileFrameX = 0;
            tile.TileFrameY = (short)(i * 18);
            tile.HasActuator = false;
            tile.IsActuated = false;
            tile.RedWire = false;
        }
        Tile baseRod = Main.tile[rodX, rodTopY + 3];
        baseRod.RedWire = true;
        for (int x = baseX - 6; x < rodX; x++)
        {
            int top = TopSolidY(x);
            Tile wire = Main.tile[x, top];
            wire.RedWire = true;
        }
        FrameArea(baseX - 13, groundY - 14, baseX + 15, groundY);

        int enemyX = rodX + 4;
        int enemyGround = TopSolidY(enemyX);
        enemyHome = new Vector2(enemyX * 16f, enemyGround * 16f - 46f);
        int index = NPC.NewNPC(new EntitySource_WorldEvent(), (int)enemyHome.X, (int)enemyHome.Y, NPCID.Zombie);
        if (index >= 0 && index < Main.npc.Length)
        {
            NPC npc = Main.npc[index];
            npc.active = true;
            npc.lifeMax = 500;
            npc.life = 500;
            npc.defense = 0;
            npc.friendly = false;
            npc.dontTakeDamage = false;
            npc.takenDamageMultiplier = 1f;
            npc.position = enemyHome;
            npc.velocity = Vector2.Zero;
            npc.noGravity = true;
            enemyIndex = index;
        }
        player.position = new Vector2((baseX - 6) * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        player.inventory[0].SetDefaults(lightningRodItemType);
        player.inventory[0].stack = 1;
        cameraFocus = new Vector2(rodX * 16f + 8f, (groundY - 8f) * 16f);
    }

    private void StageGhost(Player player)
    {
        SetConfig("RadiusTiles", 5);
        BuildPad(baseX - 13, baseX + 17);
        int[] heights = { 1, 3, 5, 6, 8, 8, 7, 6, 5, 4, 3, 2, 1, 1, 1 };
        int left = baseX - 2;
        for (int i = 0; i < heights.Length; i++)
        {
            int x = left + i;
            int height = heights[i];
            for (int y = groundY - height; y < groundY; y++)
            {
                int type;
                if (y == groundY - height)
                {
                    type = TileID.Grass;
                }
                else if (y >= groundY - 2 || i % 5 == 0)
                {
                    type = TileID.Dirt;
                }
                else if (i >= 10)
                {
                    type = TileID.Ebonstone;
                }
                else
                {
                    type = TileID.Stone;
                }
                SetTile(x, y, type);
            }
        }
        FrameArea(baseX - 13, groundY - 14, baseX + 17, groundY);

        int centerX = baseX + 5;
        int centerY = groundY - 6;
        object ghostSystem = GetSystem("BuildersKit.Common.GhostBlockSystem");
        Invoke(ghostSystem, "ApplyPulse", centerX, centerY);
        player.position = new Vector2(centerX * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        player.inventory[0].SetDefaults(ghostWandItemType);
        player.inventory[0].stack = 1;
        cameraFocus = new Vector2(centerX * 16f + 8f, (groundY - 6f) * 16f);
    }

    private void StageLodebreaker(Player player)
    {
        BuildPad(baseX - 13, baseX + 17);
        int[] heights = { 1, 3, 5, 7, 8, 8, 7, 7, 6, 6, 5, 4, 3, 2, 1 };
        int left = baseX - 1;
        for (int i = 0; i < heights.Length; i++)
        {
            int x = left + i;
            int height = heights[i];
            for (int y = groundY - height; y < groundY; y++)
            {
                int type = TileID.Stone;
                if (y == groundY - height)
                {
                    type = TileID.Grass;
                }
                else if (y >= groundY - 2)
                {
                    type = TileID.Dirt;
                }
                SetTile(x, y, type);
            }
        }
        (int Dx, int Dy, int Type)[] normal =
        {
            (2, -2, TileID.Copper),
            (2, -3, TileID.Copper),
            (3, -2, TileID.Iron),
            (3, -3, TileID.Iron),
            (3, -4, TileID.Copper),
            (4, -2, TileID.Copper),
            (4, -3, TileID.Silver),
            (4, -4, TileID.Iron),
            (5, -3, TileID.Copper),
            (5, -4, TileID.Iron),
        };
        foreach ((int dx, int dy, int type) in normal)
        {
            int x = baseX + dx;
            int y = groundY + dy;
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile)
            {
                continue;
            }
            tile.TileType = (ushort)type;
            tile.HasActuator = false;
            tile.IsActuated = false;
            normalOres.Add(new TilePos(x, y));
        }
        (int Dx, int Dy, int Type)[] actuated =
        {
            (8, -2, TileID.Gold),
            (8, -3, TileID.Gold),
            (8, -4, TileID.Silver),
            (9, -2, TileID.Silver),
            (9, -3, TileID.Gold),
            (9, -4, TileID.Silver),
            (10, -2, TileID.Gold),
            (10, -3, TileID.Silver),
        };
        foreach ((int dx, int dy, int type) in actuated)
        {
            int x = baseX + dx;
            int y = groundY + dy;
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile)
            {
                continue;
            }
            tile.TileType = (ushort)type;
            tile.HasActuator = true;
            tile.IsActuated = true;
            keptOres.Add(new TilePos(x, y));
        }
        TryPlaceObject(baseX - 3, groundY - 1, TileID.Torches);
        FrameArea(baseX - 13, groundY - 14, baseX + 17, groundY);

        player.position = new Vector2((baseX - 3) * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        player.inventory[0].SetDefaults(lodebreakerItemType);
        player.inventory[0].stack = 1;
        cameraFocus = new Vector2((baseX + 4f) * 16f, (groundY - 6.5f) * 16f);
    }

    private bool TryPlaceObject(int x, int y, int type)
    {
        if (WorldGen.PlaceObject(x, y, type, true, 0))
        {
            return true;
        }
        return WorldGen.PlaceTile(x, y, type, mute: true, forced: true, style: 0);
    }

    private void ApplyAmbientState()
    {
        Main.dayTime = true;
        Main.time = 16200.0;
        Main.dayRate = 0.0;
        if (shotIndex == 2)
        {
            Main.raining = true;
            Main.maxRaining = 0.9f;
            Main.cloudAlpha = 0.55f;
            Main.rainTime = 3600;
        }
        else
        {
            if (Main.raining || Main.rainTime != 0 || Main.cloudAlpha != 0f)
            {
                Main.StopRain();
            }
            Rain.ClearRain();
            Main.raining = false;
            Main.maxRaining = 0f;
            Main.cloudAlpha = 0f;
            Main.rainTime = 0;
        }
        Main.bloodMoon = false;
        Main.eclipse = false;
        Main.pumpkinMoon = false;
        Main.snowMoon = false;
        Main.GameZoomTarget = 2f;
        Main.playerInventory = false;
        Player player = Main.LocalPlayer;
        if (player != null)
        {
            player.InfoAccMechShowWires = shotIndex != 3 && shotIndex != 1;
            if (shotIndex == 1)
            {
                Vector2 sensorTarget = new((baseX - 3) * 16f + 8f, (groundY - 1) * 16f + 8f);
                Main.mouseX = (int)Math.Round(Main.screenWidth / 2f + (sensorTarget.X - cameraFocus.X));
                Main.mouseY = (int)Math.Round(Main.screenHeight / 2f + (sensorTarget.Y - cameraFocus.Y));
                PlayerInput.MouseX = Main.mouseX;
                PlayerInput.MouseY = Main.mouseY;
            }
            else
            {
                Main.mouseX = 5;
                Main.mouseY = Main.screenHeight - 5;
                PlayerInput.MouseX = Main.mouseX;
                PlayerInput.MouseY = Main.mouseY;
            }
            if (shotIndex == 3)
            {
                player.position = new Vector2((baseX + 5) * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
                player.velocity = Vector2.Zero;
            }
            if (shotIndex == 2 && enemyIndex >= 0 && enemyIndex < Main.npc.Length)
            {
                NPC npc = Main.npc[enemyIndex];
                if (npc.active)
                {
                    npc.position = enemyHome;
                    npc.velocity = Vector2.Zero;
                }
            }
        }
    }

    private void ClearPlayer(Player player)
    {
        for (int i = 0; i < player.inventory.Length; i++)
        {
            player.inventory[i].SetDefaults(ItemID.None);
        }
        for (int i = 0; i < player.armor.Length; i++)
        {
            player.armor[i].SetDefaults(ItemID.None);
        }
        for (int i = 0; i < player.dye.Length; i++)
        {
            player.dye[i].SetDefaults(ItemID.None);
        }
        for (int i = 0; i < player.miscEquips.Length; i++)
        {
            player.miscEquips[i].SetDefaults(ItemID.None);
            player.miscDyes[i].SetDefaults(ItemID.None);
        }
        player.selectedItem = 0;
        player.itemAnimation = 0;
        player.itemTime = 0;
        player.statLife = player.statLifeMax;
        player.statMana = player.statManaMax;
        player.velocity = Vector2.Zero;
        player.fallStart = (int)(player.position.Y / 16f);
        player.fallStart2 = player.fallStart;
        player.direction = 1;
    }

    private void PreparePlayer(Player player, int index)
    {
        player.armor[0].SetDefaults(ItemID.SilverHelmet);
        player.armor[1].SetDefaults(ItemID.SilverChainmail);
        player.armor[2].SetDefaults(ItemID.SilverGreaves);
        player.armor[3].SetDefaults(index == 1 ? ItemID.HermesBoots : ItemID.MechanicalLens);
        player.armor[4].SetDefaults(ItemID.HermesBoots);
        player.selectedItem = 0;
        player.statLife = player.statLifeMax;
        player.statMana = player.statManaMax;
        player.velocity = Vector2.Zero;
        player.fallStart = (int)(player.position.Y / 16f);
        player.fallStart2 = player.fallStart;
        player.direction = 1;
        player.InfoAccMechShowWires = index != 3 && index != 1;
    }

    private int GhostCount()
    {
        object system = GetSystem("BuildersKit.Common.GhostBlockSystem");
        return system == null ? -1 : (int)(system.GetType().GetProperty("GhostCount")?.GetValue(system) ?? -1);
    }

    private static int CountOre(List<TilePos> positions)
    {
        int count = 0;
        foreach (TilePos pos in positions)
        {
            Tile tile = Main.tile[pos.X, pos.Y];
            if (tile.HasTile && TileID.Sets.Ore[tile.TileType])
            {
                count++;
            }
        }
        return count;
    }

    private static int CountKeptOre(List<TilePos> positions)
    {
        int count = 0;
        foreach (TilePos pos in positions)
        {
            Tile tile = Main.tile[pos.X, pos.Y];
            if (tile.HasTile && tile.IsActuated && tile.HasActuator && TileID.Sets.Ore[tile.TileType])
            {
                count++;
            }
        }
        return count;
    }

    private void SaveScreenshot(string path)
    {
        GraphicsDevice graphics = Main.instance.GraphicsDevice;
        int width = graphics.PresentationParameters.BackBufferWidth;
        int height = graphics.PresentationParameters.BackBufferHeight;
        Color[] data = new Color[width * height];
        graphics.GetBackBufferData(data);
        using Texture2D texture = new(graphics, width, height);
        texture.SetData(data);
        using FileStream stream = File.Create(path);
        texture.SaveAsPng(stream, width, height);
    }

    private void Fail(string message)
    {
        Mod.Logger.Error($"{Prefix} FAIL {message}");
        done = true;
        Main.instance.Exit();
    }
}
