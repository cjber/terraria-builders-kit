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
using Terraria.Graphics;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.UI;

namespace BuildersKitCapture;

public readonly record struct TilePos(int X, int Y);

/// <summary>
/// Test-only client screenshot helper for scripts/capture.sh. It stages five scenes on a natural wooded
/// site in a fresh world, drives the real game, and saves the game backbuffer as PNGs. It only runs when
/// BUILDERS_KIT_CAPTURE=1 is set and is never included in the Builder's Kit mod package.
/// </summary>
public class BuildersKitCapture : ModSystem
{
    private const string Prefix = "BUILDERS_KIT_CAPTURE";
    private const string CapturePlayerName = "Capture";

    // Half the width of the flat, tree-free build area, and the tree-free margin around it.
    private const int Build = 13;
    private const int Margin = 3;

    // Share of the frame height above the ground line, which leaves only a few daylit tiles below it.
    private const float GroundLine = 0.83f;

    private static readonly string[] ShotFiles =
    {
        "activation-paint.png",
        "logic-sensors.png",
        "lightning-rod.png",
        "ghost-block-wand.png",
        "lodebreaker.png",
        "lead-ghost-hall.png",
        "lead-sensor-workshop.png",
    };

    // The shots one launch takes, as indexes into ShotFiles: the gallery by default, or the names listed in
    // BUILDERS_KIT_CAPTURE_ONLY (comma separated, without .png) when trying lead candidates.
    private int[] order = { 0, 1, 2, 3, 4 };

    private readonly List<TilePos> normalOres = new();
    private readonly List<TilePos> keptOres = new();

    private bool active;
    private bool done;
    private string captureDir = "";
    private int shotIndex = -1;
    private int savedCount;
    private float walkX = float.NaN;
    private int phase;
    private int timer;
    private bool waitingForSave;
    private string pendingFile = "";
    private int baseX;
    private int groundY;
    private Vector2 cameraFocus;
    private float zoom = 3f;
    private bool swing;
    private bool lightGround;
    private bool hasCameraFocus;
    private int rodX;
    private int rodTopY;
    private int nearSensorX;
    private int nearSensorY;
    private bool hasNearSensor;
    private int enemyIndex = -1;
    private Vector2 enemyHome;
    private Vector2 aimTile;
    private object config;
    private Type nearEntityType;
    private int activationPaintBrushType;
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
        public bool WallFullBright;
        public bool Invisible;
        public byte BlockType;
    }

    private readonly Dictionary<(int X, int Y), SavedTile> snapshot = new();
    private int snapLeft;
    private int snapRight;
    private int snapTop;
    private int snapBottom;


    private static void SetRedWire(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        tile.RedWire = true;
    }

    public override void Load()
    {
        active = Environment.GetEnvironmentVariable("BUILDERS_KIT_CAPTURE") == "1";
        if (!active)
        {
            return;
        }
        string only = Environment.GetEnvironmentVariable("BUILDERS_KIT_CAPTURE_ONLY") ?? "";
        if (only.Length > 0)
        {
            string[] names = only.Split(',');
            order = Enumerable.Range(0, ShotFiles.Length).Where(i => Array.IndexOf(names, ShotFiles[i].Replace(".png", "")) >= 0).ToArray();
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
        FindSite();
        PrepareSite();
        TakeSnapshot();
        ResolveContent();
        Mod.Logger.Info($"{Prefix} base=({baseX},{groundY})");
    }

    private bool Staging => active && !done && !Main.dedServ && !Main.gameMenu && hasCameraFocus;

    public override void ModifyScreenPosition()
    {
        // The game zooms about the screen centre, so the unzoomed view is centred on the focus.
        if (Staging)
        {
            Main.screenPosition = (cameraFocus - new Vector2(Main.screenWidth, Main.screenHeight) / 2f).Floor();
        }
    }

    public override void ModifyTransformMatrix(ref SpriteViewMatrix transform)
    {
        // Main.GameZoomTarget is clamped to 2x, so the capture zooms through the transform instead.
        if (Staging)
        {
            transform.Zoom = new Vector2(zoom);
        }
    }

    public override void PostUpdateInput()
    {
        // Hold the held item mid-swing so a player can see the tool in the character's hand.
        if (Staging && swing)
        {
            Player player = Main.LocalPlayer;
            int max = Math.Max(8, player.HeldItem.useAnimation);
            player.itemAnimationMax = max;
            player.itemAnimation = max / 2;
            player.itemTime = 0;
        }
    }

    public override void PostUpdateEverything()
    {
        if (Staging && lightGround)
        {
            // Dirt under the floor and the shot's subject stay unlit in daylight otherwise.
            for (int x = baseX - 14; x <= baseX + 14; x += 2)
            {
                for (int y = groundY; y <= groundY + 3; y++)
                {
                    Lighting.AddLight(x, y, 0.9f, 0.9f, 0.9f);
                }
            }
        }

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
            if (savedCount >= order.Length)
            {
                return;
            }
            StartShot(order[savedCount]);
            return;
        }
        ApplyAmbientState();
        ClearFrameClutter();
        if (shotIndex == 5 && !float.IsNaN(walkX))
        {
            // Walk on the spot so the frame catches the player mid-stride, half way into the ghost wall.
            player.position.X = walkX;
            player.velocity.X = 2.5f;
            player.direction = 1;
        }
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
            case 5:
            case 6:
                UpdateStaticShot(70);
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
            // Save the frame under a rejected name so it can be judged; the script then reports the shot missing.
            Mod.Logger.Error($"{Prefix} lodebreaker scene timed out: normal left {left}, kept {kept}/{keptOres.Count}");
            RequestSave("timeout-");
        }
    }

    private void RequestSave(string prefix = "")
    {
        waitingForSave = true;
        pendingFile = prefix + ShotFiles[shotIndex];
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
        if (savedCount >= order.Length)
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
        swing = false;
        lightGround = false;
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
        // F11 in the game: no cursor, hotbar, minimap, health bars or panels.
        Main.hideUI = true;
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
            case 5:
                StageGhostHall(player);
                break;
            case 6:
                StageSensorWorkshop(player);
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
        if (shotIndex != 2 && shotIndex != 4)
        {
            // Tile removal while staging leaves dust and gore piles that would sit in the frame.
            for (int i = 0; i < Main.dust.Length; i++)
            {
                if (Main.dust[i].active && Main.dust[i].type != DustID.Ghost && Main.dust[i].type != DustID.Paint)
                {
                    Main.dust[i].active = false;
                }
            }
            for (int i = 0; i < Main.gore.Length; i++)
            {
                Main.gore[i].active = false;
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
        Main.chatMonitor.Clear();
        if (shotIndex != 2)
        {
            for (int i = 0; i < Main.combatText.Length; i++)
            {
                Main.combatText[i].active = false;
            }
            for (int i = 0; i < Main.popupText.Length; i++)
            {
                Main.popupText[i].active = false;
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
            if (Main.npc[i].active && !(shotIndex == 2 && i == enemyIndex))
            {
                Main.npc[i].active = false;
            }
        }
    }

    private void TakeSnapshot()
    {
        snapLeft = Math.Max(1, baseX - Build - Margin - 2);
        snapRight = Math.Min(Main.maxTilesX - 2, baseX + Build + Margin + 2);
        snapTop = Math.Max(1, groundY - 36);
        snapBottom = Math.Min(Main.maxTilesY - 2, groundY + 10);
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
                    WallFullBright = tile.IsWallFullbright,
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
            tile.IsWallFullbright = saved.WallFullBright;
            tile.IsTileInvisible = saved.Invisible;
            tile.BlockType = (BlockType)saved.BlockType;
        }
    }

    private void ResolveContent()
    {
        nearEntityType = FindType("BuildersKit.Content.Tiles.PlayerNearSensorTileEntity");
        activationPaintBrushType = ModContent.Find<ModItem>("BuildersKit", "ActivationPaintbrush").Type;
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
        tile.BlockType = BlockType.Solid;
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
        tile.BlockType = BlockType.Solid;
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

    /// <summary>Picks the flattest stretch of natural grassland near spawn that has woods on both sides but none in the build area.</summary>
    private void FindSite()
    {
        const int window = Build + Margin;
        int left = Math.Max(200, Main.spawnTileX - 800);
        int right = Math.Min(Main.maxTilesX - 200, Main.spawnTileX + 800);
        var surface = new int[right - left + 1];
        var tree = new int[right - left + 2];
        for (int x = left; x <= right; x++)
        {
            surface[x - left] = GrassSurface(x);
            bool hasTree = false;
            for (int y = Main.spawnTileY - 90; y < Main.spawnTileY + 60 && !hasTree; y++)
            {
                Tile tile = Main.tile[x, y];
                hasTree = tile.HasTile && tile.TileType == TileID.Trees;
            }
            tree[x - left + 1] = tree[x - left] + (hasTree ? 1 : 0);
        }
        int Trees(int from, int to) => tree[to - left + 1] - tree[from - left];

        int best = int.MinValue;
        for (int x = left + window + 12; x <= right - window - 12; x++)
        {
            bool grass = true;
            int low = int.MaxValue, high = 0;
            for (int dx = -window; dx <= window && grass; dx++)
            {
                int y = surface[x + dx - left];
                grass = y > 0;
                if (Math.Abs(dx) <= Build)
                {
                    low = Math.Min(low, y);
                    high = Math.Max(high, y);
                }
            }
            if (!grass || Trees(x - window, x + window) > 0 || high - low > 3)
                continue;
            int woods = Trees(x - window - 10, x - window - 1) + Trees(x + window + 1, x + window + 10);
            int score = woods * 3 - (high - low) * 4;
            if (score <= best)
                continue;
            best = score;
            baseX = x;
            var heights = new List<int>();
            for (int dx = -Build; dx <= Build; dx++)
                heights.Add(surface[x + dx - left]);
            heights.Sort();
            groundY = heights[heights.Count / 2];
        }
        if (best == int.MinValue)
            Fail("no wooded grassland with a clear build area near spawn");
    }

    /// <summary>The y of open-air grass in a column, or 0 when the surface there is anything else.</summary>
    private static int GrassSurface(int x)
    {
        for (int y = Main.spawnTileY - 60; y < Main.spawnTileY + 60; y++)
        {
            Tile tile = Main.tile[x, y];
            if (tile.LiquidAmount > 0 || tile.WallType != WallID.None)
                return 0;
            if (tile.HasTile && Main.tileSolid[tile.TileType])
                return tile.TileType == TileID.Grass ? y : 0;
        }
        return 0;
    }

    /// <summary>Levels the build area into flat grass over dirt so every scene starts from the same clean ground.</summary>
    private void PrepareSite()
    {
        for (int x = baseX - Build; x <= baseX + Build; x++)
        {
            for (int y = groundY - 34; y < groundY; y++)
            {
                ClearTile(x, y);
            }
            SetTile(x, groundY, TileID.Grass);
            for (int y = groundY + 1; y <= groundY + 8; y++)
            {
                SetTile(x, y, TileID.Dirt);
            }
        }
        WorldGen.RangeFrame(baseX - Build - 2, groundY - 34, baseX + Build + 2, groundY + 9);
    }

    /// <summary>Stands the player on the site and frames the shot so the ground sits low in the picture.</summary>
    private void Frame(Player player, float shotZoom, float playerOffset, float focusOffset)
    {
        zoom = shotZoom;
        player.position = new Vector2((baseX + playerOffset) * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        player.velocity = Vector2.Zero;
        player.fallStart = player.fallStart2 = (int)(player.position.Y / 16f);
        cameraFocus = new Vector2((baseX + focusOffset) * 16f + 8f, groundY * 16f - (GroundLine - 0.5f) * Main.screenHeight / zoom);
    }

    private static void Wear(Player player, int helmet, int body, int legs)
    {
        player.armor[0].SetDefaults(helmet);
        player.armor[1].SetDefaults(body);
        player.armor[2].SetDefaults(legs);
    }

    private static void Hold(Player player, int item, int stack = 1)
    {
        player.inventory[0].SetDefaults(item);
        player.inventory[0].stack = stack;
        player.selectedItem = 0;
    }

    /// <summary>A walled room that fills the build area, with a two-tile roof and an open floor on the grass.</summary>
    private void House(int interiorHeight, int tileType, int wallType)
    {
        for (int x = baseX - Build; x <= baseX + Build; x++)
        {
            for (int y = groundY - interiorHeight - 2; y < groundY; y++)
            {
                bool shell = y <= groundY - interiorHeight - 1 || Math.Abs(x - baseX) == Build;
                if (shell)
                {
                    SetTile(x, y, tileType);
                }
                else
                {
                    Main.tile[x, y].WallType = (ushort)wallType;
                }
            }
        }
    }

    private void Place(int type, int offsetX, int y)
    {
        bool placed = type == TileID.Torches
            ? WorldGen.PlaceTile(baseX + offsetX, y, type, mute: true, forced: true)
            : WorldGen.PlaceObject(baseX + offsetX, y, type, true, 0);
        if (!placed)
        {
            Mod.Logger.Warn($"{Prefix} could not place tile {type} at offset {offsetX}");
        }
    }

    private void Furnish(int interiorHeight, params (int Type, int OffsetX, int Y)[] pieces)
    {
        foreach ((int type, int offsetX, int y) in pieces)
        {
            Place(type, offsetX, y);
        }
        Place(TileID.Chandeliers, 0, groundY - interiorHeight);
    }

    private void StageActivationPaint(Player player)
    {
        const int height = 12;
        House(height, TileID.WoodBlock, WallID.Wood);
        int panelLeft = baseX + 1;
        object paintSystem = GetSystem("BuildersKit.Common.ActivationPaintSystem");
        for (int col = 0; col < 12; col++)
        {
            for (int y = groundY - 7; y < groundY; y++)
            {
                SetTile(panelLeft + col, y, TileID.GoldBrick);
                Tile tile = Main.tile[panelLeft + col, y];
                if (col >= 6)
                {
                    tile.HasActuator = true;
                    tile.IsActuated = true;
                }
                if ((col + y) % 2 == 0)
                {
                    Invoke(paintSystem, "SetPaintedLocal", panelLeft + col, y, true);
                }
            }
        }
        FrameArea(baseX - Build, groundY - height - 3, baseX + Build, groundY);
        Furnish(
            height,
            (TileID.Bookcases, -10, groundY - 1),
            (TileID.Tables, -6, groundY - 1),
            (TileID.Lamps, -4, groundY - 1),
            (TileID.Torches, 0, groundY - 6),
            (TileID.Torches, -12, groundY - 6));
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        Hold(player, activationPaintBrushType);
        swing = true;
        lightGround = true;
        for (int x = panelLeft; x < panelLeft + 12; x++)
        {
            for (int y = groundY - 7; y < groundY; y++)
            {
                Tile lit = Main.tile[x, y];
                lit.IsTileFullbright = true;
            }
        }
        Frame(player, 3f, -2f, 3f);
    }

    private void PlaceNearSensor(int nearX, int nearY)
    {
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
    }

    private void StageSensors(Player player)
    {
        const int height = 11;
        House(height, TileID.GrayBrick, WallID.GrayBrick);
        int aboveX = baseX - 4;
        int aboveY = groundY - 1;
        Tile above = Main.tile[aboveX, aboveY];
        above.HasTile = true;
        above.TileType = (ushort)TileID.LogicSensor;
        above.TileFrameX = 0;
        above.TileFrameY = 36;

        int nearX = baseX + 3;
        int nearY = groundY - 1;
        PlaceNearSensor(nearX, nearY);
        object sensorSystem = GetSystem("BuildersKit.Common.SensorPresetSystem");
        Invoke(sensorSystem, "RequestCycle", aboveX, aboveY, 0, false);
        Invoke(sensorSystem, "RequestCycle", nearX, nearY, 0, false);

        FrameArea(baseX - Build, groundY - height - 3, baseX + Build, groundY);
        Furnish(
            height,
            (TileID.Bookcases, -10, groundY - 1),
            (TileID.Torches, -8, groundY - 3),
            (TileID.Torches, -2, groundY - 3),
            (TileID.Torches, 8, groundY - 3),
            (TileID.WorkBenches, 10, groundY - 1));
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        Hold(player, ItemID.IronHammer);
        swing = true;
        lightGround = true;
        Frame(player, 4f, 4f, 0f);
        aimTile = new Vector2(aboveX * 16f + 8f, aboveY * 16f + 8f);
    }

    private void SetupLightning(Player player)
    {
        int hillCenter = baseX + 1;
        for (int x = hillCenter - 5; x <= hillCenter + 5; x++)
        {
            int height = 6 - Math.Abs(x - hillCenter);
            for (int y = groundY - height; y < groundY; y++)
            {
                SetTile(x, y, y == groundY - height ? TileID.Grass : TileID.Dirt);
            }
        }
        rodX = hillCenter;
        int surfaceY = groundY - 6;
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
        SetRedWire(rodX, rodTopY + 3);
        for (int x = baseX - 8; x < rodX; x++)
        {
            SetRedWire(x, TopSolidY(x));
        }
        WorldGen.RangeFrame(baseX - Build, groundY - 12, baseX + Build, groundY + 1);

        int enemyX = rodX + 5;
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
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        Hold(player, lightningRodItemType);
        Frame(player, 3f, -9f, 0f);
    }

    private void StageGhost(Player player)
    {
        SetConfig("RadiusTiles", 5);
        // A thick brick wall with a plank backing, lit by illuminant coating so its inside stays bright.
        for (int x = baseX - 10; x <= baseX + 10; x++)
        {
            for (int y = groundY - 11; y < groundY; y++)
            {
                SetTile(x, y, TileID.RedBrick);
                Tile tile = Main.tile[x, y];
                tile.WallType = WallID.Planked;
                tile.IsTileFullbright = true;
            }
        }
        FrameArea(baseX - 11, groundY - 12, baseX + 11, groundY);
        object ghostSystem = GetSystem("BuildersKit.Common.GhostBlockSystem");
        Invoke(ghostSystem, "ApplyPulse", baseX, groundY - 6);
        // The pulse clears the coating on the tiles it ghosts, so light the whole wall again directly.
        for (int x = baseX - 10; x <= baseX + 10; x++)
        {
            for (int y = groundY - 11; y < groundY; y++)
            {
                Tile lit = Main.tile[x, y];
                lit.IsTileFullbright = true;
                lit.IsWallFullbright = true;
            }
        }
        swing = true;
        lightGround = true;
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        Hold(player, ghostWandItemType);
        Frame(player, 3f, 0f, 0f);
    }

    /// <summary>Lead candidate: a tall stone hall split by a brick wall, with a doorway of ghost blocks the player walks through.</summary>
    private void StageGhostHall(Player player)
    {
        const int height = 14;
        SetConfig("RadiusTiles", 5);
        House(height, TileID.WoodBlock, WallID.Planked);
        for (int x = baseX - Build + 1; x < baseX + Build; x++)
        {
            SetTile(x, groundY, TileID.WoodBlock);
            for (int y = groundY - height - 1; y < groundY; y++)
            {
                Tile wall = Main.tile[x, y];
                wall.IsWallFullbright = true;
            }
        }

        // A solid gold partition the wand has half dissolved: the lower part is see-through, the upper part still solid.
        for (int x = baseX - 1; x <= baseX + 1; x++)
        {
            for (int y = groundY - height; y < groundY; y++)
            {
                SetTile(x, y, TileID.GoldBrick);
                Tile gold = Main.tile[x, y];
                gold.IsTileFullbright = true;
            }
        }

        FrameArea(baseX - Build, groundY - height - 3, baseX + Build, groundY);
        foreach (int offset in new[] { -8, 8 })
        {
            Place(TileID.Banners, offset, groundY - height + 1);
            Place(TileID.Chandeliers, offset, groundY - height);
        }
        Place(TileID.Bookcases, -11, groundY - 1);
        Place(TileID.Tables, -6, groundY - 1);
        Place(TileID.Lamps, -4, groundY - 1);
        Place(TileID.Lamps, 6, groundY - 1);
        Place(TileID.Tables, 9, groundY - 1);
        Place(TileID.Torches, -8, groundY - 7);
        Place(TileID.Torches, 8, groundY - 7);
        Place(TileID.Torches, -4, groundY - 10);
        Place(TileID.Torches, 4, groundY - 10);

        object ghostSystem = GetSystem("BuildersKit.Common.GhostBlockSystem");
        Invoke(ghostSystem, "ApplyPulse", baseX, groundY - 3);
        lightGround = true;
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        Hold(player, ghostWandItemType);
        Frame(player, 3f, 0f, 0f);
        walkX = player.position.X;
    }

    /// <summary>Lead candidate: a furnished workshop whose Player Near sensor is wired to a row of lit lamps.</summary>
    private void StageSensorWorkshop(Player player)
    {
        const int height = 11;
        House(height, TileID.WoodBlock, WallID.Wood);
        for (int x = baseX - Build + 1; x < baseX + Build; x++)
        {
            SetTile(x, groundY, TileID.GrayBrick);
        }

        int aboveX = baseX;
        int aboveY = groundY - 1;
        Tile above = Main.tile[aboveX, aboveY];
        above.HasTile = true;
        above.TileType = (ushort)TileID.LogicSensor;
        above.TileFrameX = 0;
        above.TileFrameY = 36;

        int nearX = baseX + 5;
        int nearY = groundY - 1;
        PlaceNearSensor(nearX, nearY);
        object sensorSystem = GetSystem("BuildersKit.Common.SensorPresetSystem");
        Invoke(sensorSystem, "RequestCycle", aboveX, aboveY, 0, false);
        Invoke(sensorSystem, "RequestCycle", nearX, nearY, 0, false);

        FrameArea(baseX - Build, groundY - height - 3, baseX + Build, groundY);
        foreach (int offset in new[] { -9, -6, 8, 11 })
        {
            Place(TileID.Lamps, offset, groundY - 1);
        }
        Place(TileID.Bookcases, -11, groundY - 1);
        Place(TileID.WorkBenches, 3, groundY - 1);
        Place(TileID.Chandeliers, -6, groundY - height);
        Place(TileID.Chandeliers, 8, groundY - height);
        Place(TileID.Banners, -2, groundY - height + 1);
        Place(TileID.Banners, 12, groundY - height + 1);
        swing = true;
        lightGround = true;
        Wear(player, ItemID.GoldHelmet, ItemID.GoldChainmail, ItemID.GoldGreaves);
        Hold(player, ItemID.IronHammer);
        Frame(player, 4f, -1f, 2f);
        aimTile = new Vector2(aboveX * 16f + 8f, aboveY * 16f + 8f);
    }

    private void StageLodebreaker(Player player)
    {
        SetConfig("Radius", 14);
        const int reach = 18;
        const int chamberWidth = 12;
        const int chamberHeight = 9;
        int playerX = baseX - 5;
        for (int x = baseX - reach; x <= baseX + reach; x++)
        {
            for (int y = groundY - 20; y <= groundY + 8; y++)
            {
                double dx = (x - (baseX + 1)) / (double)chamberWidth;
                double dy = (groundY - 1 - y) / (double)chamberHeight;
                bool air = y < groundY && dx * dx + dy * dy < 1.0;
                Tile tile = Main.tile[x, y];
                if (air)
                {
                    ClearTile(x, y);
                    tile.WallType = WallID.Stone;
                    tile.IsWallFullbright = true;
                    continue;
                }
                SetTile(x, y, TileID.Stone);
                tile.WallType = WallID.Stone;
                tile.IsTileFullbright = true;
                tile.IsWallFullbright = true;

                // Veins only in the rock that touches the cavern, so the whole scene sits within the tool's reach.
                bool nearAir = dx * dx + dy * dy < 1.35 && y < groundY;
                int pick = ((x * 31 + y * 17) ^ (x * y)) & 7;
                if (!nearAir || pick >= 3 || x == baseX + 3)
                {
                    continue;
                }
                if (x < baseX + 3)
                {
                    int away = (x - playerX) * (x - playerX) + (y - (groundY - 2)) * (y - (groundY - 2));
                    if (away > 144)
                    {
                        continue;
                    }
                    tile.TileType = (ushort)(pick % 2 == 0 ? TileID.Copper : TileID.Iron);
                    normalOres.Add(new TilePos(x, y));
                }
                else
                {
                    tile.TileType = (ushort)(pick % 2 == 0 ? TileID.Gold : TileID.Silver);
                    tile.HasActuator = true;
                    tile.IsActuated = true;
                    keptOres.Add(new TilePos(x, y));
                }
            }
        }
        FrameArea(baseX - reach, groundY - 20, baseX + reach, groundY + 8);
        foreach (int offset in new[] { -9, -1, 6, 11 })
        {
            Place(TileID.Torches, offset, groundY - 1);
        }
        Wear(player, ItemID.HallowedHeadgear, ItemID.HallowedPlateMail, ItemID.HallowedGreaves);
        Hold(player, lodebreakerItemType);
        Frame(player, 3f, -5f, 1.5f);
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
        Main.hideUI = true;
        Main.playerInventory = false;
        Player player = Main.LocalPlayer;
        if (player == null)
        {
            return;
        }
        player.InfoAccMechShowWires = shotIndex != 3 && shotIndex != 1;
        player.statLife = player.statLifeMax2;
        player.statMana = player.statManaMax2;
        player.immune = true;
        player.immuneNoBlink = true;
        player.immuneTime = 2;
        if (shotIndex == 1)
        {
            // The sensor outline follows the (hidden) cursor, which hovers the Player Above Logic Sensor.
            Main.mouseX = (int)(aimTile.X - Main.screenPosition.X);
            Main.mouseY = (int)(aimTile.Y - Main.screenPosition.Y);
            PlayerInput.MouseX = Main.mouseX;
            PlayerInput.MouseY = Main.mouseY;
        }
        if (shotIndex == 3)
        {
            player.position = new Vector2(baseX * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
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
        player.armor[3].SetDefaults(ItemID.HermesBoots);
        player.selectedItem = 0;
        player.statLife = player.statLifeMax;
        player.statMana = player.statManaMax;
        player.velocity = Vector2.Zero;
        player.direction = 1;
        player.InfoAccMechShowWires = index == 0 || index == 4;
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
