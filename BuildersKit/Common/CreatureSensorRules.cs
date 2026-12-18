namespace BuildersKit.Common;

public enum CreatureFilter : byte
{
    Hostile = 0,
    TownNpc = 1,
    Critter = 2,
    Boss = 3,
}

/// <summary>
/// Pure filter and area rules for the Creature Logic Sensor, free of Terraria types.
/// </summary>
public static class CreatureSensorRules
{
    public const int FilterCount = 4;
    public const int SizeCount = 5;

    public static readonly int[] Sizes = { 3, 5, 7, 9, 13 };

    public static CreatureFilter NormalizeFilter(int filter)
    {
        int result = filter % FilterCount;
        return (CreatureFilter)(result < 0 ? result + FilterCount : result);
    }

    public static CreatureFilter NextFilter(CreatureFilter filter)
    {
        return NormalizeFilter((int)filter + 1);
    }

    public static int NormalizeSize(int size)
    {
        int result = size % SizeCount;
        return result < 0 ? result + SizeCount : result;
    }

    public static int NextSize(int size, bool reverse)
    {
        return NormalizeSize(size + (reverse ? -1 : 1));
    }

    public static int SizeTiles(int size)
    {
        return Sizes[NormalizeSize(size)];
    }

    public static string SizeLabel(int size)
    {
        int tiles = SizeTiles(size);
        return $"{tiles}x{tiles}";
    }

    public static SensorRect Area(int size, int tileX, int tileY)
    {
        int tiles = SizeTiles(size);
        return new SensorRect(
            tileX * SensorGeometry.TileSize + 7 - tiles * 8,
            tileY * SensorGeometry.TileSize + 7 - tiles * 8,
            tiles * SensorGeometry.TileSize + 2,
            tiles * SensorGeometry.TileSize + 2);
    }

    /// <summary>
    /// Bosses only match the Boss filter, town NPCs only Town NPC and critters only Critter. Hostile matches every
    /// other creature that is not friendly.
    /// </summary>
    public static bool Matches(CreatureFilter filter, bool townNpc, bool friendly, bool boss, bool critter)
    {
        return filter switch
        {
            CreatureFilter.Boss => boss,
            CreatureFilter.TownNpc => townNpc && !boss,
            CreatureFilter.Critter => critter && !townNpc && !boss,
            _ => !boss && !townNpc && !critter && !friendly,
        };
    }

    public static bool AnyMatch(SensorRect area, CreatureFilter filter, System.Collections.Generic.IReadOnlyList<CreatureBox> creatures)
    {
        for (int i = 0; i < creatures.Count; i++)
        {
            CreatureBox c = creatures[i];
            if (Matches(filter, c.TownNpc, c.Friendly, c.Boss, c.Critter) && area.Intersects(c.Rect))
            {
                return true;
            }
        }
        return false;
    }
}

public readonly record struct CreatureBox(SensorRect Rect, bool TownNpc, bool Friendly, bool Boss, bool Critter);
