using System;
using System.Collections.Generic;
using System.Linq;

namespace BuildersKit.Common;

/// <summary>A tile coordinate in the world.</summary>
public readonly record struct TilePos(int X, int Y);

/// <summary>Pure excavation rules, free of Terraria types so tests can run without tModLoader.</summary>
public static class OreExcavation
{
    public const int DefaultRadius = 8;
    public const int MinRadius = 3;
    public const int MaxRadius = 16;

    public const int DefaultBlocksPerSecond = 10;
    public const int MinBlocksPerSecond = 1;
    public const int MaxBlocksPerSecond = 20;

    public const bool DefaultAutoMine = true;
    public const bool DefaultMineActuated = false;

    /// <summary>Pickaxe power of the Lodebreaker, enough for every vanilla ore.</summary>
    public const int ToolPickPower = 200;

    public static int ClampRadius(int radius) => Math.Clamp(radius, MinRadius, MaxRadius);

    public static int ClampBlocksPerSecond(int blocksPerSecond) =>
        Math.Clamp(blocksPerSecond, MinBlocksPerSecond, MaxBlocksPerSecond);

    /// <summary>Ticks between mined blocks: 60 ticks per second divided by the chosen rate, at least one tick.</summary>
    public static int TicksPerBlock(int blocksPerSecond) => Math.Max(1, 60 / ClampBlocksPerSecond(blocksPerSecond));

    /// <summary>True when the tool's pickaxe power meets or beats the tile's pickaxe requirement.</summary>
    public static bool CanMine(int pickPower, int requiredPickPower) => pickPower >= requiredPickPower;

    /// <summary>
    /// Whether a tile is a valid auto-mining target: a present ore block that is not actuated unless enabled,
    /// and that the tool has enough pickaxe power to mine.
    /// </summary>
    public static bool CanMineTile(
        bool hasTile,
        bool isOre,
        bool isActuated,
        bool mineActuated,
        int pickPower,
        int requiredPickPower)
    {
        return hasTile
            && isOre
            && (mineActuated || !isActuated)
            && CanMine(pickPower, requiredPickPower);
    }

    /// <summary>Whether automatic mining runs for the current player state and settings.</summary>
    public static bool ShouldAutoMine(bool enabled, bool alive, bool cced, bool inventoryOpen, bool holdingTool)
    {
        return enabled && alive && !cced && !inventoryOpen && holdingTool;
    }

    /// <summary>World tile containing the given pixel coordinate, matching Terraria's tile size of 16 pixels.</summary>
    public static int TileX(float pixelX) => (int)Math.Floor(pixelX / 16f);

    public static int TileY(float pixelY) => (int)Math.Floor(pixelY / 16f);

    /// <summary>
    /// Tiles inside a circular radius around the centre tile, in mining order: nearest first, ties by row then column.
    /// </summary>
    public static IEnumerable<TilePos> ScanOrder(int centerX, int centerY, int radius)
    {
        radius = ClampRadius(radius);
        return TileCircle.ScanOrder(centerX, centerY, radius).Select(tile => new TilePos(tile.X, tile.Y));
    }

    /// <summary>First tile in mining order that the predicate reports as ore, or null when none is in range.</summary>
    public static TilePos? FindNearestOre(int centerX, int centerY, int radius, Func<int, int, bool> isOre)
    {
        foreach (TilePos pos in ScanOrder(centerX, centerY, radius))
        {
            if (isOre(pos.X, pos.Y))
            {
                return pos;
            }
        }
        return null;
    }
}
