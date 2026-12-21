using System;
using System.Collections.Generic;
using System.IO;

namespace BuildersKit.Common;

public enum RestoreAction
{
    None,
    Restore,
    Wait,
    Discard
}

public readonly record struct GhostConversionResult(bool KeepGhost, bool Changed, GhostTileData State);

public readonly record struct GhostSettings(int DurationSeconds, int RadiusTiles, int MaxRangeTiles)
{
    public static GhostSettings Default => new(GhostLogic.DurationSeconds, GhostLogic.RadiusTiles, GhostLogic.MaxRangeTiles);

    public int DurationTicks => DurationSeconds * GhostLogic.TicksPerSecond;

    public static GhostSettings Normalize(int durationSeconds, int radiusTiles, int maxRangeTiles)
        => new(
            Math.Clamp(durationSeconds, GhostLogic.MinDurationSeconds, GhostLogic.MaxDurationSeconds),
            Math.Clamp(radiusTiles, GhostLogic.MinRadiusTiles, GhostLogic.MaxRadiusTiles),
            Math.Clamp(maxRangeTiles, GhostLogic.MinMaxRangeTiles, GhostLogic.MaxMaxRangeTiles));
}

public struct GhostTileData
{
    public int X;
    public int Y;
    public ushort OriginalType;
    public short FrameX;
    public short FrameY;
    public byte BlockType;
    public byte Paint;
    public bool FullBright;
    public bool Invisible;
    public long ExpiresAtTick;
}

/// <summary>Terraria-free rules for ghosting blocks, timers, conversion state and packet data.</summary>
public static class GhostLogic
{
    public const int TicksPerSecond = 60;
    public const int DurationSeconds = 180;
    public const int MinDurationSeconds = 30;
    public const int MaxDurationSeconds = 600;
    public const int DurationTicks = DurationSeconds * TicksPerSecond;
    public const int RadiusTiles = 6;
    public const int MinRadiusTiles = 2;
    public const int MaxRadiusTiles = 10;
    public const int MaxRangeTiles = 30;
    public const int MinMaxRangeTiles = 10;
    public const int MaxMaxRangeTiles = 60;
    public const float GhostAlpha = 0.5f;

    public static bool IsGhostable(bool hasTile, bool isSolid, bool isSolidTop, bool isFrameImportant, bool isActuated)
        => hasTile && isSolid && !isSolidTop && !isFrameImportant && !isActuated;

    public static bool InRange(int dx, int dy, int radius)
        => TileCircle.Contains(dx, dy, radius);

    public static IEnumerable<(int X, int Y)> TilesInCircle(int centerX, int centerY, int radius)
        => TileCircle.Tiles(centerX, centerY, radius);

    public static (int X, int Y) ClampTarget(int originX, int originY, int targetX, int targetY, int maxRange)
    {
        int dx = targetX - originX;
        int dy = targetY - originY;
        long distSq = (long)dx * dx + (long)dy * dy;
        long maxSq = (long)maxRange * maxRange;
        if (distSq <= maxSq || distSq == 0)
            return (targetX, targetY);
        double scale = maxRange / Math.Sqrt(distSq);
        return (originX + (int)(dx * scale), originY + (int)(dy * scale));
    }

    public static bool IsExpired(long expiresAtTick, long nowTick) => nowTick >= expiresAtTick;

    public static int DiscardedCount(int removed, int restored) => removed - restored;

    public static bool ShouldRefreshExpiry(long existingExpiresAt, long newExpiresAt) => existingExpiresAt != newExpiresAt;

    public static int RemainingSeconds(long expiresAtTick, long nowTick)
    {
        long remaining = expiresAtTick - nowTick;
        if (remaining <= 0)
            return 0;
        return (int)((remaining + TicksPerSecond - 1) / TicksPerSecond);
    }

    public static string FormatClock(int seconds)
    {
        if (seconds < 0)
            seconds = 0;
        return $"{seconds / 60}:{seconds % 60:00}";
    }

    public static bool TileOverlapsBox(int tileX, int tileY, float left, float top, float right, float bottom)
    {
        float tileLeft = tileX * 16f;
        float tileTop = tileY * 16f;
        return tileLeft < right && tileLeft + 16f > left && tileTop < bottom && tileTop + 16f > top;
    }

    public static RestoreAction DecideRestore(bool currentHasTile, int currentType, int ghostTileType, long expiresAtTick, long nowTick, bool occupied = false)
    {
        if (!IsExpired(expiresAtTick, nowTick))
            return RestoreAction.None;
        if (!currentHasTile || currentType != ghostTileType)
            return RestoreAction.Discard;
        return occupied ? RestoreAction.Wait : RestoreAction.Restore;
    }

    public static GhostConversionResult ResolveConversion(GhostTileData state, bool convertedHasTile, ushort convertedType, short frameX, short frameY, byte blockType, byte paint, bool fullBright, bool invisible)
    {
        if (!convertedHasTile)
            return new GhostConversionResult(true, false, state);
        GhostTileData updated = state;
        updated.OriginalType = convertedType;
        updated.FrameX = frameX;
        updated.FrameY = frameY;
        updated.BlockType = blockType;
        updated.Paint = paint;
        updated.FullBright = fullBright;
        updated.Invisible = invisible;
        bool changed = updated.OriginalType != state.OriginalType || updated.FrameX != state.FrameX || updated.FrameY != state.FrameY || updated.BlockType != state.BlockType || updated.Paint != state.Paint || updated.FullBright != state.FullBright || updated.Invisible != state.Invisible;
        return new GhostConversionResult(true, changed, updated);
    }
}

public static class GhostCodec
{
    public const byte Version = 1;
    public const int MaxSavedGhosts = 200000;

    public static void Write(BinaryWriter writer, in GhostTileData data)
    {
        writer.Write(Version);
        writer.Write(data.X);
        writer.Write(data.Y);
        writer.Write(data.OriginalType);
        writer.Write(data.FrameX);
        writer.Write(data.FrameY);
        writer.Write(data.BlockType);
        writer.Write(data.Paint);
        writer.Write(data.FullBright);
        writer.Write(data.Invisible);
        writer.Write(data.ExpiresAtTick);
    }

    public static GhostTileData Read(BinaryReader reader)
    {
        byte version = reader.ReadByte();
        if (version != Version)
            throw new InvalidDataException($"Unsupported ghost tile data version {version}.");
        return new GhostTileData
        {
            X = reader.ReadInt32(),
            Y = reader.ReadInt32(),
            OriginalType = reader.ReadUInt16(),
            FrameX = reader.ReadInt16(),
            FrameY = reader.ReadInt16(),
            BlockType = reader.ReadByte(),
            Paint = reader.ReadByte(),
            FullBright = reader.ReadBoolean(),
            Invisible = reader.ReadBoolean(),
            ExpiresAtTick = reader.ReadInt64()
        };
    }

    public static void WriteWorld(BinaryWriter writer, long worldTick, IEnumerable<GhostTileData> tiles)
    {
        var list = new List<GhostTileData>(tiles);
        writer.Write(worldTick);
        writer.Write(list.Count);
        for (int i = 0; i < list.Count; i++)
            Write(writer, list[i]);
    }

    public static bool TryReadWorld(BinaryReader reader, out long worldTick, out List<GhostTileData> tiles)
    {
        worldTick = 0;
        tiles = new List<GhostTileData>();
        long savedTick = reader.ReadInt64();
        int count = reader.ReadInt32();
        if (count < 0 || count > MaxSavedGhosts)
            return false;
        for (int i = 0; i < count; i++)
            tiles.Add(Read(reader));
        worldTick = savedTick;
        return true;
    }
}
