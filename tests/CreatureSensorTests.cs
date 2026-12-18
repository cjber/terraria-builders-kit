using BuildersKit.Common;
using static Tests.TestRunner;

namespace Tests;

internal static class CreatureSensorTests
{
    public static void Run()
    {
        Sizes();
        FilterCycle();
        AreaIsCentred();
        FilterMatching();
        AnyMatchUsesAreaAndFilter();
        KindRoutesThroughSensorGeometry();
    }

    private static void Sizes()
    {
        Equal("five creature sensor sizes", CreatureSensorRules.SizeCount, 5);
        int[] expected = { 3, 5, 7, 9, 13 };
        for (int i = 0; i < expected.Length; i++)
        {
            Equal($"size {i} tiles", CreatureSensorRules.SizeTiles(i), expected[i]);
        }
        Equal("size cycles forward and wraps", CreatureSensorRules.NextSize(4, false), 0);
        Equal("size cycles back and wraps", CreatureSensorRules.NextSize(0, true), 4);
        Equal("negative size normalises", CreatureSensorRules.NormalizeSize(-1), 4);
        Equal("size label", CreatureSensorRules.SizeLabel(4), "13x13");
    }

    private static void FilterCycle()
    {
        Equal("hostile cycles to town NPC", CreatureSensorRules.NextFilter(CreatureFilter.Hostile), CreatureFilter.TownNpc);
        Equal("boss wraps to hostile", CreatureSensorRules.NextFilter(CreatureFilter.Boss), CreatureFilter.Hostile);
        Equal("out of range filter normalises", CreatureSensorRules.NormalizeFilter(-1), CreatureFilter.Boss);
        Equal("large filter normalises", CreatureSensorRules.NormalizeFilter(6), CreatureFilter.Critter);
    }

    private static void AreaIsCentred()
    {
        SensorRect area = CreatureSensorRules.Area(1, 100, 80);
        Equal("5x5 area width", area.Width, 5 * 16 + 2);
        Equal("area x centred on the tile", area.X, 100 * 16 + 7 - 5 * 8);
        Equal("area y centred on the tile", area.Y, 80 * 16 + 7 - 5 * 8);
        Check("sensor tile sits inside its own area", area.Intersects(new SensorRect(100 * 16, 80 * 16, 16, 16)));
    }

    private static void FilterMatching()
    {
        Check("hostile matches a zombie", CreatureSensorRules.Matches(CreatureFilter.Hostile, false, false, false, false));
        Check("hostile skips a town NPC", !CreatureSensorRules.Matches(CreatureFilter.Hostile, true, true, false, false));
        Check("hostile skips a critter", !CreatureSensorRules.Matches(CreatureFilter.Hostile, false, true, false, true));
        Check("hostile skips a friendly creature", !CreatureSensorRules.Matches(CreatureFilter.Hostile, false, true, false, false));
        Check("hostile skips a boss", !CreatureSensorRules.Matches(CreatureFilter.Hostile, false, false, true, false));
        Check("town NPC filter matches a town NPC", CreatureSensorRules.Matches(CreatureFilter.TownNpc, true, true, false, false));
        Check("town NPC filter skips a zombie", !CreatureSensorRules.Matches(CreatureFilter.TownNpc, false, false, false, false));
        Check("critter filter matches a bunny", CreatureSensorRules.Matches(CreatureFilter.Critter, false, true, false, true));
        Check("critter filter skips a zombie", !CreatureSensorRules.Matches(CreatureFilter.Critter, false, false, false, false));
        Check("boss filter matches a boss", CreatureSensorRules.Matches(CreatureFilter.Boss, false, false, true, false));
        Check("boss filter skips a zombie", !CreatureSensorRules.Matches(CreatureFilter.Boss, false, false, false, false));
    }

    private static void AnyMatchUsesAreaAndFilter()
    {
        SensorRect area = CreatureSensorRules.Area(0, 50, 50);
        var inside = new CreatureBox(new SensorRect(50 * 16, 50 * 16, 20, 40), false, false, false, false);
        var outside = new CreatureBox(new SensorRect(60 * 16, 50 * 16, 20, 40), false, false, false, false);
        var friend = new CreatureBox(new SensorRect(50 * 16, 50 * 16, 20, 40), true, true, false, false);
        Check("hostile inside the area is found", CreatureSensorRules.AnyMatch(area, CreatureFilter.Hostile, new[] { inside }));
        Check("hostile outside the area is ignored", !CreatureSensorRules.AnyMatch(area, CreatureFilter.Hostile, new[] { outside }));
        Check("town NPC inside is ignored by the hostile filter", !CreatureSensorRules.AnyMatch(area, CreatureFilter.Hostile, new[] { friend }));
        Check("town NPC inside is found by the town NPC filter", CreatureSensorRules.AnyMatch(area, CreatureFilter.TownNpc, new[] { outside, friend }));
        Check("no creatures means no match", !CreatureSensorRules.AnyMatch(area, CreatureFilter.Hostile, System.Array.Empty<CreatureBox>()));
    }

    private static void KindRoutesThroughSensorGeometry()
    {
        Equal("creature kind area", SensorGeometry.SensorArea(SensorGeometry.KindCreature, 2, 10, 10), CreatureSensorRules.Area(2, 10, 10));
        Equal("creature kind label", SensorGeometry.SensorLabel(SensorGeometry.KindCreature, 3), "9x9");
    }
}
