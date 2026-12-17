using System;
using System.Collections.Generic;

namespace BuildersKit.Common;

public readonly record struct RodPoint(float X, float Y);

/// <summary>Pure lightning rod rules with no Terraria types so tests can run without tModLoader.</summary>
public static class LightningRodRules
{
    public const string CopperBarRecipeGroup = "BuildersKit:AnyCopperBar";

    public const int TileSize = 16;
    public const int RodHeightTiles = 4;
    public const int FrameStep = 18;

    public const int DefaultDamage = 100;
    public const int MinDamage = 1;
    public const int MaxDamage = 500;

    public const int DefaultRadiusTiles = 8;
    public const int MinRadiusTiles = 2;
    public const int MaxRadiusTiles = 30;

    public const int DefaultCooldownTicks = 60;
    public const int MinCooldownTicks = 10;
    public const int MaxCooldownTicks = 600;

    public const int DefaultAttractRangeTiles = 60;
    public const int MinAttractRangeTiles = 10;
    public const int MaxAttractRangeTiles = 120;

    public const int DefaultKnockback = 4;
    public const int MinKnockback = 0;
    public const int MaxKnockback = 20;

    public const int DefaultElectrifiedSeconds = 4;
    public const int MinElectrifiedSeconds = 0;
    public const int MaxElectrifiedSeconds = 10;
    public const int ElectrifiedTicksPerSecond = 60;
    public const int ElectrifiedTicks = DefaultElectrifiedSeconds * ElectrifiedTicksPerSecond;

    public static int ClampDamage(int damage) => Math.Clamp(damage, MinDamage, MaxDamage);

    public static int ClampRadiusTiles(int tiles) => Math.Clamp(tiles, MinRadiusTiles, MaxRadiusTiles);

    public static int ClampCooldownTicks(int ticks) => Math.Clamp(ticks, MinCooldownTicks, MaxCooldownTicks);

    public static int ClampAttractRangeTiles(int tiles) => Math.Clamp(tiles, MinAttractRangeTiles, MaxAttractRangeTiles);

    public static int ClampKnockback(int knockback) => Math.Clamp(knockback, MinKnockback, MaxKnockback);

    public static int ClampElectrifiedSeconds(int seconds) => Math.Clamp(seconds, MinElectrifiedSeconds, MaxElectrifiedSeconds);

    public static int ElectrifiedTicksForSeconds(int seconds) => ClampElectrifiedSeconds(seconds) * ElectrifiedTicksPerSecond;

    public static int RadiusPixels(int tiles) => ClampRadiusTiles(tiles) * TileSize;

    public static float AttractRangePixels(int tiles) => ClampAttractRangeTiles(tiles) * (float)TileSize;

    public static bool CanStrike(int nowTick, int lastStrikeTick, int cooldownTicks)
    {
        if (lastStrikeTick < 0 || nowTick < lastStrikeTick)
            return true;
        return nowTick - lastStrikeTick >= ClampCooldownTicks(cooldownTicks);
    }

    public static bool ShouldTriggerFromWire(bool enabled, int nowTick, int lastStrikeTick, int cooldownTicks) =>
        enabled && CanStrike(nowTick, lastStrikeTick, cooldownTicks);

    public static bool ShouldAttractNaturalLightning(bool enabled, bool isStorming, bool hasOpenSky, int nearestRodIndex) =>
        enabled && isStorming && hasOpenSky && nearestRodIndex >= 0;

    public static bool IsOpenToSky(Func<int, bool> isBlockingAtY, int topTileY)
    {
        if (isBlockingAtY == null || topTileY < 0)
            return false;
        for (int y = topTileY - 1; y >= 0; y--)
        {
            if (isBlockingAtY(y))
                return false;
        }
        return true;
    }

    public static bool IsWithinAttractRange(float x, float y, float rodX, float rodY, int attractRangeTiles)
    {
        float range = AttractRangePixels(attractRangeTiles);
        float dx = x - rodX;
        float dy = y - rodY;
        return dx * dx + dy * dy <= range * range;
    }

    public static bool ShouldAcceptRemoteStrike(bool attractEnabled, bool isStorming, bool hasOpenSky, bool senderInRange, bool canStrike) =>
        attractEnabled && isStorming && hasOpenSky && senderInRange && canStrike;

    public static int DamageAt(float distancePixels, float radiusPixels, int baseDamage)
    {
        if (baseDamage <= 0 || radiusPixels <= 0f || distancePixels > radiusPixels)
            return 0;
        if (distancePixels < 0f)
            distancePixels = 0f;
        float t = distancePixels / radiusPixels;
        int damage = (int)MathF.Round(baseDamage * (1f - 0.5f * t));
        return Math.Max(1, damage);
    }

    public static int SegmentIndex(int frameY) => frameY < 0 ? 0 : frameY / FrameStep;

    public static int TopTileY(int segmentTileY, int frameY) => segmentTileY - SegmentIndex(frameY);

    public static RodPoint RodTopCenter(int tileX, int topTileY) =>
        new(tileX * TileSize + TileSize * 0.5f, topTileY * TileSize);

    public static RodPoint RodBaseCenter(int tileX, int topTileY) =>
        new(tileX * TileSize + TileSize * 0.5f, (topTileY + RodHeightTiles) * TileSize);

    public static int FindNearestRod(float x, float y, IReadOnlyList<RodPoint> rods, float rangePixels)
    {
        if (rods == null || rods.Count == 0 || rangePixels < 0f)
            return -1;
        int best = -1;
        float bestDistSq = rangePixels * rangePixels;
        for (int i = 0; i < rods.Count; i++)
        {
            float dx = rods[i].X - x;
            float dy = rods[i].Y - y;
            float distSq = dx * dx + dy * dy;
            if (distSq <= bestDistSq && (best < 0 || distSq < bestDistSq))
            {
                best = i;
                bestDistSq = distSq;
            }
        }
        return best;
    }
}
