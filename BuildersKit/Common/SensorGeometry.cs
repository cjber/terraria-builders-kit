using System.Collections.Generic;

namespace BuildersKit.Common;

public readonly record struct SensorRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;

    public int Bottom => Y + Height;

    public bool Intersects(SensorRect other)
    {
        return X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;
    }
}

public readonly record struct SensorPreset(int WidthTiles, int HeightTiles);

/// <summary>
/// Pure detection-area rules shared by the mod and the standalone tests.
/// All rectangles include a 1 pixel margin around the tile area, matching the
/// vanilla Player Above sensor rectangle at preset 0.
/// </summary>
public static class SensorGeometry
{
    public const int TileSize = 16;
    public const int PlayerAbovePresetCount = 8;
    public const int PlayerNearPresetCount = 5;
    public const byte KindPlayerAbove = 0;
    public const byte KindPlayerNear = 1;
    public const byte KindCreature = 2;

    public static readonly SensorPreset[] PlayerAbovePresets =
    {
        new(5, 10),
        new(3, 10),
        new(1, 10),
        new(5, 5),
        new(3, 5),
        new(1, 5),
        new(7, 10),
        new(5, 15)
    };

    public static readonly int[] PlayerNearSizes = { 1, 3, 5, 7, 9 };

    public static int NormalizePlayerAbovePreset(int preset)
    {
        return Wrap(preset, PlayerAbovePresetCount);
    }

    public static int NormalizePlayerNearPreset(int preset)
    {
        return Wrap(preset, PlayerNearPresetCount);
    }

    public static int NextPlayerAbovePreset(int preset)
    {
        return (NormalizePlayerAbovePreset(preset) + 1) % PlayerAbovePresetCount;
    }

    public static int NextPlayerNearPreset(int preset)
    {
        return (NormalizePlayerNearPreset(preset) + 1) % PlayerNearPresetCount;
    }

    public static int PreviousPlayerAbovePreset(int preset)
    {
        return (NormalizePlayerAbovePreset(preset) + PlayerAbovePresetCount - 1) % PlayerAbovePresetCount;
    }

    public static int PreviousPlayerNearPreset(int preset)
    {
        return (NormalizePlayerNearPreset(preset) + PlayerNearPresetCount - 1) % PlayerNearPresetCount;
    }

    public static SensorPreset PlayerAbovePresetAt(int preset)
    {
        return PlayerAbovePresets[NormalizePlayerAbovePreset(preset)];
    }

    public static int PlayerNearSizeAt(int preset)
    {
        return PlayerNearSizes[NormalizePlayerNearPreset(preset)];
    }

    public static SensorRect PlayerAboveArea(int preset, int tileX, int tileY)
    {
        SensorPreset p = PlayerAbovePresetAt(preset);
        int width = p.WidthTiles * TileSize + 2;
        int height = p.HeightTiles * TileSize + 2;
        int x = tileX * TileSize + 7 - p.WidthTiles * 8;
        int y = (tileY - p.HeightTiles) * TileSize - 1;
        return new SensorRect(x, y, width, height);
    }

    public static SensorRect PlayerNearArea(int preset, int tileX, int tileY)
    {
        int sizeTiles = PlayerNearSizeAt(preset);
        int size = sizeTiles * TileSize + 2;
        int x = tileX * TileSize + 7 - sizeTiles * 8;
        int y = tileY * TileSize + 7 - sizeTiles * 8;
        return new SensorRect(x, y, size, size);
    }

    public static SensorRect SensorArea(byte kind, int preset, int tileX, int tileY)
    {
        return kind switch
        {
            KindPlayerAbove => PlayerAboveArea(preset, tileX, tileY),
            KindCreature => CreatureSensorRules.Area(preset, tileX, tileY),
            _ => PlayerNearArea(preset, tileX, tileY),
        };
    }

    public static bool AnyIntersects(SensorRect area, IReadOnlyList<SensorRect> playerRects)
    {
        for (int i = 0; i < playerRects.Count; i++)
        {
            if (area.Intersects(playerRects[i]))
            {
                return true;
            }
        }
        return false;
    }

    public static string PlayerAboveLabel(int preset)
    {
        SensorPreset p = PlayerAbovePresetAt(preset);
        return $"{p.WidthTiles}x{p.HeightTiles}";
    }

    public static string PlayerNearLabel(int preset)
    {
        int size = PlayerNearSizeAt(preset);
        return $"{size}x{size}";
    }

    public static string SensorLabel(byte kind, int preset)
    {
        return kind switch
        {
            KindPlayerAbove => PlayerAboveLabel(preset),
            KindCreature => CreatureSensorRules.SizeLabel(preset),
            _ => PlayerNearLabel(preset),
        };
    }

    public static int PackPreset(int x, int y, int preset)
    {
        return (x & 0x3FFF) | ((y & 0x3FFF) << 14) | ((preset & 7) << 28);
    }

    public static (int X, int Y, int Preset) UnpackPreset(int packed)
    {
        return (packed & 0x3FFF, (packed >> 14) & 0x3FFF, (packed >> 28) & 7);
    }

    private static int Wrap(int value, int count)
    {
        int result = value % count;
        return result < 0 ? result + count : result;
    }
}
