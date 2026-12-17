using BuildersKit.Common;
using static Tests.TestRunner;

namespace Tests;

internal static class LightningRodTests
{
    public static void Run()
    {
        // Defaults and clamps
        Check("default damage is 100", LightningRodRules.DefaultDamage == 100);
        Check("default radius is 8 tiles", LightningRodRules.DefaultRadiusTiles == 8);
        Check("default cooldown is 60 ticks", LightningRodRules.DefaultCooldownTicks == 60);
        Check("default attraction range is 60 tiles", LightningRodRules.DefaultAttractRangeTiles == 60);
        Check("default knockback is 4", LightningRodRules.DefaultKnockback == 4);
        Check("default electrified time is 4 seconds", LightningRodRules.DefaultElectrifiedSeconds == 4);
        Check("rod is four tiles tall", LightningRodRules.RodHeightTiles == 4);
        Check("damage clamps low", LightningRodRules.ClampDamage(-5) == LightningRodRules.MinDamage);
        Check("damage clamps high", LightningRodRules.ClampDamage(9999) == LightningRodRules.MaxDamage);
        Check("radius clamps low", LightningRodRules.ClampRadiusTiles(0) == LightningRodRules.MinRadiusTiles);
        Check("radius clamps high", LightningRodRules.ClampRadiusTiles(100) == LightningRodRules.MaxRadiusTiles);
        Check("cooldown clamps low", LightningRodRules.ClampCooldownTicks(1) == LightningRodRules.MinCooldownTicks);
        Check("cooldown clamps high", LightningRodRules.ClampCooldownTicks(5000) == LightningRodRules.MaxCooldownTicks);
        Check("attraction range clamps low", LightningRodRules.ClampAttractRangeTiles(1) == LightningRodRules.MinAttractRangeTiles);
        Check("attraction range clamps high", LightningRodRules.ClampAttractRangeTiles(1000) == LightningRodRules.MaxAttractRangeTiles);
        Check("knockback clamps low", LightningRodRules.ClampKnockback(-4) == LightningRodRules.MinKnockback);
        Check("knockback clamps high", LightningRodRules.ClampKnockback(100) == LightningRodRules.MaxKnockback);
        Check("electrified seconds clamp low", LightningRodRules.ClampElectrifiedSeconds(-2) == LightningRodRules.MinElectrifiedSeconds);
        Check("electrified seconds clamp high", LightningRodRules.ClampElectrifiedSeconds(99) == LightningRodRules.MaxElectrifiedSeconds);
        Check("radius in pixels uses tiles", LightningRodRules.RadiusPixels(8) == 128);
        Check("radius pixels clamps too", LightningRodRules.RadiusPixels(999) == LightningRodRules.MaxRadiusTiles * 16);
        Check("attract range in pixels uses tiles", LightningRodRules.AttractRangePixels(60) == 60f * 16f);
        Check("attract range pixels clamps too", LightningRodRules.AttractRangePixels(999) == LightningRodRules.MaxAttractRangeTiles * 16f);
        Check("zero electrified seconds turns the debuff off", LightningRodRules.ElectrifiedTicksForSeconds(0) == 0);
        Check("electrified seconds convert to ticks", LightningRodRules.ElectrifiedTicksForSeconds(4) == 240);
        Check("electrified ticks clamp too", LightningRodRules.ElectrifiedTicksForSeconds(99) == LightningRodRules.MaxElectrifiedSeconds * 60);

        // Strike cooldown
        Check("never struck is ready", LightningRodRules.CanStrike(0, -1, 60));
        Check("struck this tick is not ready", !LightningRodRules.CanStrike(100, 100, 60));
        Check("struck 59 ticks ago is not ready", !LightningRodRules.CanStrike(159, 100, 60));
        Check("struck 60 ticks ago is ready", LightningRodRules.CanStrike(160, 100, 60));
        Check("struck 61 ticks ago is ready", LightningRodRules.CanStrike(161, 100, 60));
        Check("clock moving backwards is ready", LightningRodRules.CanStrike(10, 100, 60));
        Check("cooldown lower bound applies", !LightningRodRules.CanStrike(5, 0, 1));
        Check("cooldown lower bound becomes 10", LightningRodRules.CanStrike(10, 0, 1));
        Check("wire disabled never triggers", !LightningRodRules.ShouldTriggerFromWire(false, 500, -1, 60));
        Check("wire enabled triggers when ready", LightningRodRules.ShouldTriggerFromWire(true, 500, -1, 60));
        Check("wire enabled respects cooldown", !LightningRodRules.ShouldTriggerFromWire(true, 510, 500, 60));

        // Natural attraction
        Check("attract disabled does nothing", !LightningRodRules.ShouldAttractNaturalLightning(false, true, true, 0));
        Check("attract outside a storm does nothing", !LightningRodRules.ShouldAttractNaturalLightning(true, false, true, 0));
        Check("attract under a roof does nothing", !LightningRodRules.ShouldAttractNaturalLightning(true, true, false, 0));
        Check("attract enabled with no rod does nothing", !LightningRodRules.ShouldAttractNaturalLightning(true, true, true, -1));
        Check("attract enabled with a rod triggers", LightningRodRules.ShouldAttractNaturalLightning(true, true, true, 0));

        Check("open sky with nothing above", LightningRodRules.IsOpenToSky(_ => false, 100));
        Check("a roof blocks the sky", !LightningRodRules.IsOpenToSky(y => y == 40, 100));
        Check("a block below the top is ignored", LightningRodRules.IsOpenToSky(y => y >= 100, 100));
        Check("rod at the top of the world has open sky", LightningRodRules.IsOpenToSky(_ => true, 0));
        Check("negative top tile has no sky", !LightningRodRules.IsOpenToSky(_ => false, -1));
        Check("null sky check does not count as open", !LightningRodRules.IsOpenToSky(null!, 100));

        // Remote strike validation
        Check("remote strike accepted when everything is valid",
            LightningRodRules.ShouldAcceptRemoteStrike(true, true, true, true, true));
        Check("remote strike disabled by config",
            !LightningRodRules.ShouldAcceptRemoteStrike(false, true, true, true, true));
        Check("remote strike needs a storm",
            !LightningRodRules.ShouldAcceptRemoteStrike(true, false, true, true, true));
        Check("remote strike needs open sky",
            !LightningRodRules.ShouldAcceptRemoteStrike(true, true, false, true, true));
        Check("remote strike needs the sender in range",
            !LightningRodRules.ShouldAcceptRemoteStrike(true, true, true, false, true));
        Check("remote strike respects the cooldown",
            !LightningRodRules.ShouldAcceptRemoteStrike(true, true, true, true, false));
        Check("sender at the rod is in range",
            LightningRodRules.IsWithinAttractRange(100f, 100f, 100f, 100f, 60));
        Check("sender on the range boundary is in range",
            LightningRodRules.IsWithinAttractRange(100f + 960f, 100f, 100f, 100f, 60));
        Check("sender outside the range is ignored",
            !LightningRodRules.IsWithinAttractRange(100f + 961f, 100f, 100f, 100f, 60));
        Check("sender diagonal distance counts",
            !LightningRodRules.IsWithinAttractRange(100f + 700f, 100f + 700f, 100f, 100f, 60));
        Check("range clamps to the configured minimum",
            LightningRodRules.IsWithinAttractRange(100f + 160f, 100f, 100f, 100f, 1));
        Check("sender outside the minimum range is ignored",
            !LightningRodRules.IsWithinAttractRange(100f + 161f, 100f, 100f, 100f, 1));

        // Damage falloff
        Check("center of strike takes full damage", LightningRodRules.DamageAt(0f, 128f, 100) == 100);
        Check("half radius takes 75 percent", LightningRodRules.DamageAt(64f, 128f, 100) == 75);
        Check("edge of radius takes 50 percent", LightningRodRules.DamageAt(128f, 128f, 100) == 50);
        Check("just outside radius takes nothing", LightningRodRules.DamageAt(128.5f, 128f, 100) == 0);
        Check("zero base damage deals nothing", LightningRodRules.DamageAt(0f, 128f, 0) == 0);
        Check("zero radius deals nothing", LightningRodRules.DamageAt(0f, 0f, 100) == 0);
        Check("negative distance is treated as center", LightningRodRules.DamageAt(-10f, 128f, 100) == 100);
        Check("tiny base damage still deals at least one in range", LightningRodRules.DamageAt(128f, 128f, 1) == 1);
        Check("damage at edge rounds to nearest", LightningRodRules.DamageAt(42f, 128f, 101) == 84);

        // Multitile coordinates
        Check("top segment has index zero", LightningRodRules.SegmentIndex(0) == 0);
        Check("second segment has index one", LightningRodRules.SegmentIndex(18) == 1);
        Check("third segment has index two", LightningRodRules.SegmentIndex(36) == 2);
        Check("bottom segment has index three", LightningRodRules.SegmentIndex(54) == 3);
        Check("negative frame is treated as top", LightningRodRules.SegmentIndex(-18) == 0);
        Check("base segment resolves to top y", LightningRodRules.TopTileY(100, 54) == 97);
        Check("second segment resolves to top y", LightningRodRules.TopTileY(100, 18) == 99);
        Check("top segment resolves to itself", LightningRodRules.TopTileY(100, 0) == 100);
        var top = LightningRodRules.RodTopCenter(10, 20);
        CheckClose("rod top center x", top.X, 168f);
        CheckClose("rod top center y", top.Y, 320f);
        var bottom = LightningRodRules.RodBaseCenter(10, 20);
        CheckClose("rod base center x", bottom.X, 168f);
        CheckClose("rod base center y", bottom.Y, 384f);

        // Nearest rod selection
        var rods = new List<RodPoint>
        {
            new(100f, 0f),
            new(50f, 0f),
            new(40f, 0f),
        };
        Check("empty rod list finds none", LightningRodRules.FindNearestRod(0f, 0f, new List<RodPoint>(), 100f) == -1);
        Check("null rod list finds none", LightningRodRules.FindNearestRod(0f, 0f, null!, 100f) == -1);
        Check("nearest rod wins", LightningRodRules.FindNearestRod(0f, 0f, rods, 100f) == 2);
        Check("nearest rod within range from between", LightningRodRules.FindNearestRod(45f, 0f, rods, 100f) == 1);
        Check("rod outside range is ignored", LightningRodRules.FindNearestRod(0f, 0f, rods, 39f) == -1);
        Check("rod exactly on range boundary counts", LightningRodRules.FindNearestRod(0f, 0f, rods, 40f) == 2);
        Check("tie picks the first rod", LightningRodRules.FindNearestRod(0f, 0f, new List<RodPoint> { new(-10f, 0f), new(10f, 0f) }, 20f) == 0);
        Check("negative range finds none", LightningRodRules.FindNearestRod(0f, 0f, rods, -1f) == -1);
        Check("electrified lasts four seconds", LightningRodRules.ElectrifiedTicks == 240);
    }
}
