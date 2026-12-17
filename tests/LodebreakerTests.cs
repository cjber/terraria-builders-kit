using BuildersKit.Common;
using static Tests.TestRunner;

namespace Tests;

internal static class LodebreakerTests
{
    public static void Run()
    {
        Equal("default radius is used", OreExcavation.ClampRadius(OreExcavation.DefaultRadius), 8);
        Equal("radius clamps low", OreExcavation.ClampRadius(0), OreExcavation.MinRadius);
        Equal("radius clamps high", OreExcavation.ClampRadius(999), OreExcavation.MaxRadius);
        Equal("mine rate clamps low", OreExcavation.ClampBlocksPerSecond(0), OreExcavation.MinBlocksPerSecond);
        Equal("mine rate clamps high", OreExcavation.ClampBlocksPerSecond(100), OreExcavation.MaxBlocksPerSecond);
        Equal("10 blocks per second is 6 ticks", OreExcavation.TicksPerBlock(10), 6);
        Equal("20 blocks per second is 3 ticks", OreExcavation.TicksPerBlock(20), 3);
        Equal("1 block per second is 60 ticks", OreExcavation.TicksPerBlock(1), 60);
        Equal("faster than allowed still mines at least every tick", OreExcavation.TicksPerBlock(999), 3);
        Equal("pixel to tile uses floor", OreExcavation.TileX(16f * 5 + 15.9f), 5);
        Equal("pixel to tile on boundary", OreExcavation.TileY(16f * 7), 7);

        Equal("tool pick power is 200", OreExcavation.ToolPickPower, 200);
        Equal("pickaxe power meets an equal requirement", OreExcavation.CanMine(200, 200), true);
        Equal("pickaxe power below a requirement cannot mine", OreExcavation.CanMine(200, 210), false);
        Equal("no pickaxe requirement can always be mined", OreExcavation.CanMine(1, 0), true);

        Equal(
            "a plain ore block is a valid target",
            OreExcavation.CanMineTile(hasTile: true, isOre: true, isActuated: false, mineActuated: false, pickPower: 200, requiredPickPower: 0),
            true);
        Equal(
            "empty space is not a valid target",
            OreExcavation.CanMineTile(hasTile: false, isOre: true, isActuated: false, mineActuated: false, pickPower: 200, requiredPickPower: 0),
            false);
        Equal(
            "a non-ore block is not a valid target",
            OreExcavation.CanMineTile(hasTile: true, isOre: false, isActuated: false, mineActuated: false, pickPower: 200, requiredPickPower: 0),
            false);
        Equal(
            "actuated ore is skipped by default",
            OreExcavation.CanMineTile(hasTile: true, isOre: true, isActuated: true, mineActuated: false, pickPower: 200, requiredPickPower: 0),
            false);
        Equal(
            "actuated ore is mined when enabled",
            OreExcavation.CanMineTile(hasTile: true, isOre: true, isActuated: true, mineActuated: true, pickPower: 200, requiredPickPower: 0),
            true);
        Equal(
            "ore above the pickaxe power is skipped",
            OreExcavation.CanMineTile(hasTile: true, isOre: true, isActuated: false, mineActuated: true, pickPower: 200, requiredPickPower: 210),
            false);
        Equal(
            "ore equal to the pickaxe power is mined",
            OreExcavation.CanMineTile(hasTile: true, isOre: true, isActuated: false, mineActuated: false, pickPower: 200, requiredPickPower: 200),
            true);

        Equal(
            "auto mining runs when enabled and holding the tool",
            OreExcavation.ShouldAutoMine(enabled: true, alive: true, cced: false, inventoryOpen: false, holdingTool: true),
            true);
        Equal(
            "auto mining stops when disabled in config",
            OreExcavation.ShouldAutoMine(enabled: false, alive: true, cced: false, inventoryOpen: false, holdingTool: true),
            false);
        Equal(
            "auto mining stops when dead",
            OreExcavation.ShouldAutoMine(enabled: true, alive: false, cced: false, inventoryOpen: false, holdingTool: true),
            false);
        Equal(
            "auto mining stops while crowd controlled",
            OreExcavation.ShouldAutoMine(enabled: true, alive: true, cced: true, inventoryOpen: false, holdingTool: true),
            false);
        Equal(
            "auto mining stops while the inventory is open",
            OreExcavation.ShouldAutoMine(enabled: true, alive: true, cced: false, inventoryOpen: true, holdingTool: true),
            false);
        Equal(
            "auto mining stops when the tool is not held",
            OreExcavation.ShouldAutoMine(enabled: true, alive: true, cced: false, inventoryOpen: false, holdingTool: false),
            false);

        var order = OreExcavation.ScanOrder(100, 200, 2).ToList();
        Equal("small radius clamps to the minimum in scan", order.Count, 29);
        Equal("circle excludes corners", order.Contains(new TilePos(103, 203)), false);
        Equal("circle includes diagonal neighbours", order.Contains(new TilePos(102, 201)), true);
        Equal("scan starts at the centre", order[0], new TilePos(100, 200));
        Equal("second ring comes before the outer ring", order[1], new TilePos(100, 199));
        Equal("ties sort by row then column", string.Join(";", order.Take(5).Select(p => $"{p.X},{p.Y}")), "100,200;100,199;99,200;101,200;100,201");
        Equal("small radius clamps to the minimum", OreExcavation.ScanOrder(0, 0, 1).Count(), OreExcavation.ScanOrder(0, 0, OreExcavation.MinRadius).Count());

        var ores = new HashSet<(int X, int Y)> { (103, 200), (100, 203) };
        TilePos? nearest = OreExcavation.FindNearestOre(100, 200, 4, (x, y) => ores.Contains((x, y)));
        Equal("finds the nearest ore", nearest, new TilePos(103, 200));
        ores.Add((101, 200));
        Equal("closer ore wins", OreExcavation.FindNearestOre(100, 200, 4, (x, y) => ores.Contains((x, y))), new TilePos(101, 200));
        Equal("ore outside the radius is ignored", OreExcavation.FindNearestOre(0, 0, 3, (x, y) => x == 4 && y == 0), null);
        Equal("no ore returns null", OreExcavation.FindNearestOre(50, 50, 8, (_, _) => false), null);
        Equal("ore on the centre tile is found", OreExcavation.FindNearestOre(50, 50, 8, (x, y) => x == 50 && y == 50), new TilePos(50, 50));
        Equal("search visits every tile once", OreExcavation.ScanOrder(-50, -50, 16).Distinct().Count(), OreExcavation.ScanOrder(-50, -50, 16).Count());

        var skipped = new HashSet<(int X, int Y)> { (101, 200) };
        var mineable = new HashSet<(int X, int Y)> { (102, 200) };
        Equal(
            "an unmineable nearer ore does not block a further mineable one",
            OreExcavation.FindNearestOre(100, 200, 4, (x, y) => mineable.Contains((x, y)) && !skipped.Contains((x, y))),
            new TilePos(102, 200));
    }
}
