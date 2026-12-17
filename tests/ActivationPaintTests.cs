using BuildersKit.Common;
using static Tests.TestRunner;

namespace Tests;

internal static class ActivationPaintTests
{
    public static void Run()
    {
        Rgb bright = new Rgb(255, 200, 100);
        Check("unpainted active color is unchanged", AppearanceTint.Adjust(bright, false, false) == bright);
        Check("unpainted inactive color is unchanged", AppearanceTint.Adjust(bright, true, false) == bright);

        Rgb white = new Rgb(255, 255, 255);
        Check("painted active white dims to 102", AppearanceTint.Adjust(white, false, true) == new Rgb(102, 102, 102));
        Check("painted active mid color dims per channel", AppearanceTint.Adjust(new Rgb(100, 200, 50), false, true) == new Rgb(40, 80, 20));

        Check("painted inactive white recovers 255", AppearanceTint.Adjust(new Rgb(102, 102, 102), true, true) == new Rgb(255, 255, 255));
        Equal("painted inactive 40 recovers 100", AppearanceTint.Recover(40), 100);
        Equal("painted inactive 16 recovers 40", AppearanceTint.Recover(16), 40);
        Equal("painted inactive 101 recovers 253", AppearanceTint.Recover(101), 253);
        Equal("painted inactive black stays black", AppearanceTint.Recover(0), 0);
        Equal("recover clamps at 255", AppearanceTint.Recover(255), 255);

        bool dimMatches = true;
        bool recoverClose = true;
        for (int channel = 0; channel <= 255; channel++)
        {
            byte dimmed = AppearanceTint.Dim((byte)channel);
            if (dimmed != (byte)(0.4 * channel))
                dimMatches = false;
            byte recovered = AppearanceTint.Recover(dimmed);
            if (Math.Abs(recovered - channel) > 2)
                recoverClose = false;
        }
        Check("Dim matches vanilla (byte)(0.4 * channel)", dimMatches);
        Check("Recover(Dim(c)) is within 2 of c for all bytes", recoverClose);

        Check("unpainted active looks active", !AppearanceTint.LooksInactive(false, false));
        Check("unpainted inactive looks inactive", AppearanceTint.LooksInactive(true, false));
        Check("painted active looks inactive", AppearanceTint.LooksInactive(false, true));
        Check("painted inactive looks active", !AppearanceTint.LooksInactive(true, true));
        Check("unpainted light scale is 1", Math.Abs(AppearanceTint.LightScale(false, false) - 1f) < 1e-6f);
        Check("painted active light scale is 0.4", Math.Abs(AppearanceTint.LightScale(false, true) - 0.4f) < 1e-6f);
        Check("painted inactive light scale is 2.5", Math.Abs(AppearanceTint.LightScale(true, true) - 2.5f) < 1e-6f);
        Check("painted inactive light scale restores full light", Math.Abs(1f * 0.4f * AppearanceTint.LightScale(true, true) - 1f) < 1e-6f);

        PaintMap map = new PaintMap();
        Equal("new map is empty", map.Count, 0);
        Check("empty map does not contain tile", !map.Contains(10, 20));
        Check("set adds tile", map.Set(10, 20));
        Check("set reports duplicate", !map.Set(10, 20));
        Equal("duplicate set keeps count", map.Count, 1);
        Check("map contains tile", map.Contains(10, 20));
        Check("map does not contain neighbour", !map.Contains(11, 20));
        Check("remove removes tile", map.Remove(10, 20));
        Check("remove absent tile is false", !map.Remove(10, 20));
        Equal("count after remove", map.Count, 0);

        (int X, int Y)[] points = { (0, 0), (1, 2), (8399, 2399), (-5, 7), (123456, 654321) };
        bool packed = true;
        foreach ((int x, int y) in points)
        {
            if (PaintMap.Unpack(PaintMap.Pack(x, y)) != (x, y))
                packed = false;
        }
        Check("pack and unpack round trip", packed);

        map.Set(3, 4);
        map.Set(50, 60);
        int[] data = map.ToIntArray();
        Equal("ToIntArray writes two ints per tile", data.Length, 4);
        PaintMap loaded = new PaintMap();
        loaded.LoadFromIntArray(data);
        Equal("LoadFromIntArray restores count", loaded.Count, 2);
        Check("restored tile 3,4", loaded.Contains(3, 4));
        Check("restored tile 50,60", loaded.Contains(50, 60));
        loaded.LoadFromIntArray(new[] { 7, 8, 9, 10, 99 });
        Equal("LoadFromIntArray ignores trailing half pair", loaded.Count, 2);
        Check("LoadFromIntArray replaces previous tiles", loaded.Contains(7, 8));
        Check("LoadFromIntArray drops old tiles", !loaded.Contains(3, 4));
        loaded.LoadFromIntArray(new[] { 1, 1, 1, 1 });
        Equal("LoadFromIntArray deduplicates", loaded.Count, 1);
        loaded.LoadFromIntArray(Array.Empty<int>());
        Equal("LoadFromIntArray clears on empty", loaded.Count, 0);

        PaintMap pruned = new PaintMap();
        pruned.Set(1, 1);
        pruned.Set(2, 2);
        pruned.Set(3, 3);
        var removed = pruned.Prune((x, y) => x != 2);
        Equal("prune removes one tile", removed.Count, 1);
        Check("prune reports removed coordinate", removed[0] == (2, 2));
        Equal("prune leaves kept tiles", pruned.Count, 2);
        Check("prune keeps tile 1,1", pruned.Contains(1, 1));
        Check("prune drops tile 2,2", !pruned.Contains(2, 2));
        var removedNone = pruned.Prune((x, y) => true);
        Equal("prune reports nothing when all kept", removedNone.Count, 0);
        pruned.Clear();
        Equal("clear empties map", pruned.Count, 0);

        Check("world origin is in world", PaintRules.InWorld(0, 0, 8400, 2400));
        Check("world last tile is in world", PaintRules.InWorld(8399, 2399, 8400, 2400));
        Check("x at width is outside world", !PaintRules.InWorld(8400, 0, 8400, 2400));
        Check("negative y is outside world", !PaintRules.InWorld(0, -1, 8400, 2400));

        bool InRange(int tx, int ty, int boost = 0, int block = 0)
        {
            return PaintRules.InPaintRange(160f, 160f, 20f, 42f, tx, ty, 5, 4, boost, block);
        }
        Check("target inside brush reach", InRange(10, 10));
        Check("target at near x edge", InRange(5, 6));
        Check("target at far x edge", InRange(15, 14));
        Check("target just past near x edge", !InRange(4, 6));
        Check("target just past far x edge", !InRange(16, 6));
        Check("target just above near y edge", !InRange(10, 5));
        Check("target just below far y edge", !InRange(10, 15));
        Check("tileBoost extends reach left", InRange(3, 6, boost: 2));
        Check("tileBoost extends reach right", InRange(17, 6, boost: 2));
        Check("tileBoost extends reach up", InRange(10, 4, boost: 2));
        Check("tileBoost extends reach down", InRange(10, 16, boost: 2));
        Check("blockRange extends reach left", InRange(4, 6, block: 1));
        Check("blockRange extends reach down", InRange(10, 15, block: 1));

        Check("can apply on unpainted tile with paint", PaintRules.CanApply(true, true, false, true));
        Check("cannot apply on air", !PaintRules.CanApply(false, true, false, true));
        Check("cannot apply out of range", !PaintRules.CanApply(true, false, false, true));
        Check("cannot apply to already painted tile", !PaintRules.CanApply(true, true, true, true));
        Check("cannot apply without paint", !PaintRules.CanApply(true, true, false, false));
        Check("can scrape painted tile", PaintRules.CanScrape(true, true, true));
        Check("cannot scrape unpainted tile", !PaintRules.CanScrape(true, true, false));
        Check("cannot scrape out of range", !PaintRules.CanScrape(true, false, true));
        Check("cannot scrape air", !PaintRules.CanScrape(false, true, true));

        Equal("Activation Paint costs 25 copper", PaintBalance.PaintPriceCopper, 25);
        Equal("Activation Paintbrush costs 1 gold", PaintBalance.BrushPriceCopper, 10000);
        Equal("Activation Paint recipe makes 5", PaintBalance.PaintRecipeOutput, 5);
        Equal("Activation Paint recipe uses 1 Actuator", PaintBalance.PaintRecipeActuators, 1);
        Equal("Activation Paintbrush recipe uses 2 Actuators", PaintBalance.BrushRecipeActuators, 2);

        PaintMap edgeMap = new PaintMap();
        edgeMap.Set(-1, 0);
        edgeMap.Set(0, 0);
        var edgeRemoved = edgeMap.Prune((x, y) => PaintRules.InWorld(x, y, 8400, 2400));
        Equal("prune removes out of world tile", edgeRemoved.Count, 1);
        Check("prune keeps in world tile", edgeMap.Contains(0, 0));
    }
}
