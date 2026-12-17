using BuildersKit.Common;
using static Tests.TestRunner;

namespace Tests;

internal static class TileCircleTests
{
    public static void Run()
    {
        Equal("radius 0 contains only the center", TileCircle.Tiles(5, 6, 0).Count(), 1);
        Equal("radius 1 contains 5 tiles", TileCircle.Tiles(0, 0, 1).Count(), 5);
        Equal("radius 2 contains 13 tiles", TileCircle.Tiles(0, 0, 2).Count(), 13);
        Check("radius 1 excludes diagonal corner", !TileCircle.Tiles(0, 0, 1).Contains((1, 1)));
        Check("scan order starts at the center", TileCircle.ScanOrder(10, 20, 2).First() == (10, 20));
        Equal("scan order has the circle size", TileCircle.ScanOrder(10, 20, 2).Count(), 13);
        Check("scan order visits each tile once", TileCircle.ScanOrder(-5, -5, 8).Distinct().Count() == TileCircle.ScanOrder(-5, -5, 8).Count());
    }
}
