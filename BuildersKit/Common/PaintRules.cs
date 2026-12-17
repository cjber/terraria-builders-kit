namespace BuildersKit.Common;

/// <summary>Pure rules for where and when Activation Paint can be applied or scraped.</summary>
public static class PaintRules
{
    public static bool InWorld(int x, int y, int maxTilesX, int maxTilesY)
    {
        return x >= 0 && y >= 0 && x < maxTilesX && y < maxTilesY;
    }

    /// <summary>
    /// Matches the vanilla Paintbrush reach check from Player.PlaceThing_Paintbrush.
    /// </summary>
    public static bool InPaintRange(
        float playerX,
        float playerY,
        float playerWidth,
        float playerHeight,
        int targetX,
        int targetY,
        int tileRangeX,
        int tileRangeY,
        int tileBoost,
        int blockRange)
    {
        return playerX / 16f - tileRangeX - tileBoost - blockRange <= targetX
            && (playerX + playerWidth) / 16f + tileRangeX + tileBoost - 1f + blockRange >= targetX
            && playerY / 16f - tileRangeY - tileBoost - blockRange <= targetY
            && (playerY + playerHeight) / 16f + tileRangeY + tileBoost - 2f + blockRange >= targetY;
    }

    public static bool CanApply(bool hasTile, bool inRange, bool alreadyPainted, bool hasPaint)
    {
        return hasTile && inRange && !alreadyPainted && hasPaint;
    }

    public static bool CanScrape(bool hasTile, bool inRange, bool painted)
    {
        return hasTile && inRange && painted;
    }
}
