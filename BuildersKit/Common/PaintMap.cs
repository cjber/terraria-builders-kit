using System;
using System.Collections.Generic;

namespace BuildersKit.Common;

/// <summary>
/// The set of tiles painted with Activation Paint, keyed by coordinates and free of Terraria types.
/// </summary>
public sealed class PaintMap
{
    private readonly HashSet<long> painted = new();

    public int Count => painted.Count;

    public static long Pack(int x, int y)
    {
        return ((long)x << 32) | (uint)y;
    }

    public static (int X, int Y) Unpack(long key)
    {
        return ((int)(key >> 32), (int)(uint)key);
    }

    public bool Contains(int x, int y)
    {
        return painted.Contains(Pack(x, y));
    }

    public bool Set(int x, int y)
    {
        return painted.Add(Pack(x, y));
    }

    public bool Remove(int x, int y)
    {
        return painted.Remove(Pack(x, y));
    }

    public void Clear()
    {
        painted.Clear();
    }

    /// <summary>Flat [x, y, x, y, ...] pairs for world saves and network sync.</summary>
    public int[] ToIntArray()
    {
        int[] result = new int[painted.Count * 2];
        int index = 0;
        foreach (long key in painted)
        {
            (int x, int y) = Unpack(key);
            result[index++] = x;
            result[index++] = y;
        }
        return result;
    }

    /// <summary>Replaces the set from flat pairs. A trailing unpaired coordinate is ignored.</summary>
    public void LoadFromIntArray(IReadOnlyList<int> data)
    {
        Clear();
        if (data is null)
            return;
        for (int i = 0; i + 1 < data.Count; i += 2)
            Set(data[i], data[i + 1]);
    }

    /// <summary>
    /// Removes tiles that the predicate rejects and returns the removed coordinates.
    /// </summary>
    public List<(int X, int Y)> Prune(Func<int, int, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);
        List<(int X, int Y)> removed = new();
        List<long> keys = new();
        foreach (long key in painted)
        {
            (int x, int y) = Unpack(key);
            if (!keep(x, y))
            {
                keys.Add(key);
                removed.Add((x, y));
            }
        }
        foreach (long key in keys)
            painted.Remove(key);
        return removed;
    }
}
