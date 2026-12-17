using System;

namespace BuildersKit.Common;

/// <summary>A color as three 8-bit channels, kept free of XNA types for tests.</summary>
public readonly record struct Rgb(byte R, byte G, byte B);

/// <summary>
/// Pure light-tint rules for Activation Paint. Vanilla inactive tiles multiply their light by 0.4
/// (Tile.actColor), so painting a tile flips whether that 0.4 tint applies.
/// </summary>
public static class AppearanceTint
{
    public const double InactiveLightFactor = 0.4;

    /// <summary>Whether a tile should be drawn with the inactive look.</summary>
    public static bool LooksInactive(bool actuallyInactive, bool activationPainted)
    {
        return actuallyInactive ^ activationPainted;
    }

    /// <summary>
    /// Applies the appearance flip to a tile's final draw color. Unpainted tiles keep their color.
    /// Painted active tiles are dimmed like inactive tiles; painted inactive tiles recover the
    /// undimmed color.
    /// </summary>
    public static Rgb Adjust(Rgb finalColor, bool actuallyInactive, bool activationPainted)
    {
        if (!activationPainted)
            return finalColor;
        return actuallyInactive
            ? new Rgb(Recover(finalColor.R), Recover(finalColor.G), Recover(finalColor.B))
            : new Rgb(Dim(finalColor.R), Dim(finalColor.G), Dim(finalColor.B));
    }

    /// <summary>Multiplier applied to a float light vector for high/medium quality sliced block lighting.</summary>
    public static float LightScale(bool actuallyInactive, bool activationPainted)
    {
        if (!activationPainted)
            return 1f;
        return actuallyInactive ? 2.5f : (float)InactiveLightFactor;
    }

    /// <summary>Matches vanilla Tile.actColor: (byte)(0.4 * channel).</summary>
    public static byte Dim(byte channel)
    {
        return (byte)(InactiveLightFactor * channel);
    }

    /// <summary>
    /// Undoes Dim. Since Dim(c) is floor(0.4 * c), ceil(Dim(c) / 0.4) recovers c within 2/255.
    /// </summary>
    public static byte Recover(byte dimmed)
    {
        int recovered = (dimmed * 5 + 1) / 2;
        return (byte)Math.Min(255, recovered);
    }
}
