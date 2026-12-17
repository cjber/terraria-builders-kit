using BuildersKit.Common;
using static Tests.TestRunner;

namespace Tests;

internal static class SensorTests
{
    public static void Run()
    {
        AbovePresetList();
        AboveDefaultMatchesVanilla();
        AboveAreaSizes();
        AboveHorizontalCenterAndVerticalSpan();
        NearPresetList();
        NearAreaSizesAndCenter();
        CycleWraps();
        NegativeAndLargePresetsNormalize();
        IntersectionRules();
        PackingRoundTrips();
        Labels();
        SensorAreaAndLabels();
    }

    private static void AbovePresetList()
    {
        Check("eight Player Above presets", SensorGeometry.PlayerAbovePresetCount == 8);
        (int W, int H)[] expected = { (5, 10), (3, 10), (1, 10), (5, 5), (3, 5), (1, 5), (7, 10), (5, 15) };
        for (int i = 0; i < expected.Length; i++)
        {
            SensorPreset p = SensorGeometry.PlayerAbovePresetAt(i);
            Check($"Player Above preset {i} is {expected[i].W}x{expected[i].H}", p.WidthTiles == expected[i].W && p.HeightTiles == expected[i].H);
        }
    }

    private static void AboveDefaultMatchesVanilla()
    {
        for (int x = 5; x < 200; x += 37)
        {
            for (int y = 11; y < 150; y += 31)
            {
                SensorRect area = SensorGeometry.PlayerAboveArea(0, x, y);
                Check($"default above area equals vanilla rectangle at ({x},{y})", area == new SensorRect(x * 16 - 33, y * 16 - 161, 82, 162));
            }
        }
    }

    private static void AboveAreaSizes()
    {
        (int W, int H, int PxW, int PxH)[] expected =
        {
            (5, 10, 82, 162),
            (3, 10, 50, 162),
            (1, 10, 18, 162),
            (5, 5, 82, 82),
            (3, 5, 50, 82),
            (1, 5, 18, 82),
            (7, 10, 114, 162),
            (5, 15, 82, 242)
        };
        for (int i = 0; i < expected.Length; i++)
        {
            SensorRect area = SensorGeometry.PlayerAboveArea(i, 40, 90);
            Check($"Player Above preset {i} pixel size {expected[i].PxW}x{expected[i].PxH}", area.Width == expected[i].PxW && area.Height == expected[i].PxH);
            Check($"Player Above preset {i} tile size with margins", area.Width == expected[i].W * 16 + 2 && area.Height == expected[i].H * 16 + 2);
        }
    }

    private static void AboveHorizontalCenterAndVerticalSpan()
    {
        int tileX = 100;
        int tileY = 80;
        for (int i = 0; i < SensorGeometry.PlayerAbovePresetCount; i++)
        {
            SensorRect area = SensorGeometry.PlayerAboveArea(i, tileX, tileY);
            SensorPreset preset = SensorGeometry.PlayerAbovePresetAt(i);
            Check($"above preset {i} is horizontally centered on tile {tileX}", area.X + area.Width / 2 == tileX * 16 + 8);
            Check($"above preset {i} top is {preset.HeightTiles} tiles above sensor", area.Y == (tileY - preset.HeightTiles) * 16 - 1);
            Check($"above preset {i} bottom includes the sensor tile top edge plus margin", area.Bottom == tileY * 16 + 1);
        }
    }

    private static void NearPresetList()
    {
        Check("five Player Near presets", SensorGeometry.PlayerNearPresetCount == 5);
        int[] expected = { 1, 3, 5, 7, 9 };
        for (int i = 0; i < expected.Length; i++)
        {
            Check($"Player Near preset {i} is {expected[i]}x{expected[i]}", SensorGeometry.PlayerNearSizeAt(i) == expected[i]);
        }
    }

    private static void NearAreaSizesAndCenter()
    {
        int tileX = 60;
        int tileY = 70;
        int[] expectedSizes = { 18, 50, 82, 114, 146 };
        for (int i = 0; i < expectedSizes.Length; i++)
        {
            SensorRect area = SensorGeometry.PlayerNearArea(i, tileX, tileY);
            Check($"Player Near preset {i} pixel size {expectedSizes[i]}", area.Width == expectedSizes[i] && area.Height == expectedSizes[i]);
            Check($"Player Near preset {i} centered horizontally", area.X + area.Width / 2 == tileX * 16 + 8);
            Check($"Player Near preset {i} centered vertically", area.Y + area.Height / 2 == tileY * 16 + 8);
        }
        SensorRect one = SensorGeometry.PlayerNearArea(0, tileX, tileY);
        Check("1x1 Player Near covers just the sensor tile with margins", one == new SensorRect(tileX * 16 - 1, tileY * 16 - 1, 18, 18));
    }

    private static void CycleWraps()
    {
        int above = 0;
        for (int i = 1; i <= 8; i++)
        {
            above = SensorGeometry.NextPlayerAbovePreset(above);
            Check($"Player Above cycle step {i}", above == i % 8);
        }
        int near = 0;
        for (int i = 1; i <= 5; i++)
        {
            near = SensorGeometry.NextPlayerNearPreset(near);
            Check($"Player Near cycle step {i}", near == i % 5);
        }
        int aboveBack = 0;
        for (int i = 1; i <= 8; i++)
        {
            aboveBack = SensorGeometry.PreviousPlayerAbovePreset(aboveBack);
            Check($"Player Above reverse cycle step {i}", aboveBack == (8 - i) % 8);
        }
        int nearBack = 0;
        for (int i = 1; i <= 5; i++)
        {
            nearBack = SensorGeometry.PreviousPlayerNearPreset(nearBack);
            Check($"Player Near reverse cycle step {i}", nearBack == (5 - i) % 5);
        }
    }

    private static void NegativeAndLargePresetsNormalize()
    {
        Check("above -1 wraps to 7", SensorGeometry.NormalizePlayerAbovePreset(-1) == 7);
        Check("above 6 stays 6", SensorGeometry.NormalizePlayerAbovePreset(6) == 6);
        Check("above 8 wraps to 0", SensorGeometry.NormalizePlayerAbovePreset(8) == 0);
        Check("near -1 wraps to 4", SensorGeometry.NormalizePlayerNearPreset(-1) == 4);
        Check("near 7 wraps to 2", SensorGeometry.NormalizePlayerNearPreset(7) == 2);
    }

    private static void IntersectionRules()
    {
        SensorRect area = new SensorRect(100, 100, 50, 50);
        Check("overlapping rectangles intersect", area.Intersects(new SensorRect(140, 140, 20, 20)));
        Check("touching right edge does not intersect", !area.Intersects(new SensorRect(150, 100, 20, 20)));
        Check("touching bottom edge does not intersect", !area.Intersects(new SensorRect(100, 150, 20, 20)));
        Check("partial overlap intersects", area.Intersects(new SensorRect(90, 90, 20, 20)));

        int tileX = 50;
        int tileY = 40;
        SensorRect near1 = SensorGeometry.PlayerNearArea(0, tileX, tileY);
        Check("1x1 near detects player on sensor tile", SensorGeometry.AnyIntersects(near1, new[] { new SensorRect(tileX * 16, tileY * 16, 20, 42) }));
        Check("1x1 near ignores player one tile to the right", !SensorGeometry.AnyIntersects(near1, new[] { new SensorRect((tileX + 1) * 16 + 4, tileY * 16, 20, 42) }));

        SensorRect near3 = SensorGeometry.PlayerNearArea(1, tileX, tileY);
        Check("3x3 near detects player in diagonal neighbor tile", SensorGeometry.AnyIntersects(near3, new[] { new SensorRect((tileX + 1) * 16 + 4, (tileY + 1) * 16 + 4, 20, 42) }));
        Check("3x3 near ignores player two tiles to the right", !SensorGeometry.AnyIntersects(near3, new[] { new SensorRect((tileX + 2) * 16 + 4, tileY * 16, 20, 42) }));

        SensorRect near9 = SensorGeometry.PlayerNearArea(4, tileX, tileY);
        Check("9x9 near detects player four tiles up-left", SensorGeometry.AnyIntersects(near9, new[] { new SensorRect((tileX - 4) * 16 + 4, (tileY - 4) * 16 + 12, 20, 42) }));
        Check("9x9 near ignores player five tiles to the right", !SensorGeometry.AnyIntersects(near9, new[] { new SensorRect((tileX + 5) * 16 + 4, tileY * 16, 20, 42) }));

        int[] widths = { 5, 3, 1, 5, 3, 1, 7, 5 };
        int[] heights = { 10, 10, 10, 5, 5, 5, 10, 15 };
        for (int i = 0; i < widths.Length; i++)
        {
            int w = widths[i];
            int h = heights[i];
            SensorRect above = SensorGeometry.PlayerAboveArea(i, tileX, tileY);
            SensorRect leftEdge = new SensorRect((tileX - (w / 2)) * 16, (tileY - h) * 16, 20, 42);
            Check($"above preset {i} detects player at left edge", SensorGeometry.AnyIntersects(above, new[] { leftEdge }));
            if (w > 1)
            {
                SensorRect outsideLeft = new SensorRect((tileX - (w / 2) - 1) * 16 - 12, (tileY - h) * 16, 20, 42);
                Check($"above preset {i} ignores player outside left edge", !SensorGeometry.AnyIntersects(above, new[] { outsideLeft }));
            }
            SensorRect topEdge = new SensorRect(tileX * 16, (tileY - h) * 16, 20, 42);
            Check($"above preset {i} detects player at top edge", SensorGeometry.AnyIntersects(above, new[] { topEdge }));
            SensorRect below = new SensorRect(tileX * 16, tileY * 16 + 2, 20, 42);
            Check($"above preset {i} ignores player below the sensor", !SensorGeometry.AnyIntersects(above, new[] { below }));
        }
    }

    private static void PackingRoundTrips()
    {
        (int X, int Y, int Preset)[] cases = { (0, 0, 1), (1, 2, 5), (8399, 2399, 3), (1234, 567, 2), (4321, 1234, 7), (16383, 16383, 6) };
        foreach ((int x, int y, int preset) in cases)
        {
            int packed = SensorGeometry.PackPreset(x, y, preset);
            (int X, int Y, int Preset) unpacked = SensorGeometry.UnpackPreset(packed);
            Check($"pack roundtrip ({x},{y},{preset})", unpacked == (x, y, preset));
        }
    }

    private static void Labels()
    {
        Check("above label 0", SensorGeometry.PlayerAboveLabel(0) == "5x10");
        Check("above label 5", SensorGeometry.PlayerAboveLabel(5) == "1x5");
        Check("above label 6", SensorGeometry.PlayerAboveLabel(6) == "7x10");
        Check("above label 7", SensorGeometry.PlayerAboveLabel(7) == "5x15");
        Check("near label 0", SensorGeometry.PlayerNearLabel(0) == "1x1");
        Check("near label 4", SensorGeometry.PlayerNearLabel(4) == "9x9");
    }

    private static void SensorAreaAndLabels()
    {
        SensorRect above = SensorGeometry.SensorArea(SensorGeometry.KindPlayerAbove, 7, 40, 90);
        Check("SensorArea maps Player Above kind", above == SensorGeometry.PlayerAboveArea(7, 40, 90));
        SensorRect near = SensorGeometry.SensorArea(SensorGeometry.KindPlayerNear, 4, 40, 90);
        Check("SensorArea maps Player Near kind", near == SensorGeometry.PlayerNearArea(4, 40, 90));
        Check("SensorLabel maps Player Above kind", SensorGeometry.SensorLabel(SensorGeometry.KindPlayerAbove, 6) == "7x10");
        Check("SensorLabel maps Player Near kind", SensorGeometry.SensorLabel(SensorGeometry.KindPlayerNear, 4) == "9x9");
    }
}
