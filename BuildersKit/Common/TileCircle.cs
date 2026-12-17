using System;
using System.Collections.Generic;
using System.Linq;

namespace BuildersKit.Common;

/// <summary>Circle-of-tiles helpers shared by the ghost wand and the Lodebreaker.</summary>
public static class TileCircle
{
    public static bool Contains(int dx, int dy, int radius)
    {
        return dx * dx + dy * dy <= radius * radius;
    }

    /// <summary>All tile coordinates inside a circular radius, row by row.</summary>
    public static IEnumerable<(int X, int Y)> Tiles(int centerX, int centerY, int radius)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (Contains(dx, dy, radius))
                {
                    yield return (centerX + dx, centerY + dy);
                }
            }
        }
    }

    /// <summary>
    /// Tiles inside a circular radius, nearest first, ties sorted by row then column.
    /// </summary>
    public static IEnumerable<(int X, int Y)> ScanOrder(int centerX, int centerY, int radius)
    {
        long limit = (long)radius * radius;
        var tiles = new List<(int X, int Y, int DistanceSquared)>();
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int distanceSquared = dx * dx + dy * dy;
                if (distanceSquared > limit)
                {
                    continue;
                }
                tiles.Add((centerX + dx, centerY + dy, distanceSquared));
            }
        }
        return tiles
            .OrderBy(tile => tile.DistanceSquared)
            .ThenBy(tile => tile.Y)
            .ThenBy(tile => tile.X)
            .Select(tile => (tile.X, tile.Y));
    }
}
