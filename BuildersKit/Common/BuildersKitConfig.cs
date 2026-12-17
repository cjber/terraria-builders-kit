using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace BuildersKit.Common;

/// <summary>
/// One config for the bundle, grouped into a section per feature. Every feature has its own switch
/// so a player can keep the bundle installed and turn off anything they do not want.
/// </summary>
public class BuildersKitConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    public static BuildersKitConfig Instance => ModContent.GetInstance<BuildersKitConfig>();

    [Header("ActivationPaint")]
    [DefaultValue(true)]
    public bool EnableActivationPaint { get; set; } = true;

    [Header("Sensors")]
    [DefaultValue(true)]
    public bool EnableSensorResize { get; set; } = true;

    [DefaultValue(true)]
    public bool ShowAreaMessages { get; set; } = true;

    [DefaultValue(true)]
    public bool ShowAreaPreview { get; set; } = true;

    [Header("LightningRod")]
    [DefaultValue(true)]
    public bool EnableLightningRod { get; set; } = true;

    [DefaultValue(true)]
    public bool AttractNaturalLightning { get; set; } = true;

    [DefaultValue(true)]
    public bool WireTriggersStrike { get; set; } = true;

    [Range(LightningRodRules.MinDamage, LightningRodRules.MaxDamage)]
    [Increment(5)]
    [Slider]
    [DefaultValue(LightningRodRules.DefaultDamage)]
    public int StrikeDamage { get; set; } = LightningRodRules.DefaultDamage;

    [Range(LightningRodRules.MinRadiusTiles, LightningRodRules.MaxRadiusTiles)]
    [Increment(1)]
    [Slider]
    [DefaultValue(LightningRodRules.DefaultRadiusTiles)]
    public int StrikeRadiusTiles { get; set; } = LightningRodRules.DefaultRadiusTiles;

    [Range(LightningRodRules.MinCooldownTicks, LightningRodRules.MaxCooldownTicks)]
    [Increment(5)]
    [Slider]
    [DefaultValue(LightningRodRules.DefaultCooldownTicks)]
    public int CooldownTicks { get; set; } = LightningRodRules.DefaultCooldownTicks;

    [Range(LightningRodRules.MinAttractRangeTiles, LightningRodRules.MaxAttractRangeTiles)]
    [Increment(5)]
    [Slider]
    [DefaultValue(LightningRodRules.DefaultAttractRangeTiles)]
    public int AttractRangeTiles { get; set; } = LightningRodRules.DefaultAttractRangeTiles;

    [Range(LightningRodRules.MinKnockback, LightningRodRules.MaxKnockback)]
    [Increment(1)]
    [Slider]
    [DefaultValue(LightningRodRules.DefaultKnockback)]
    public int StrikeKnockback { get; set; } = LightningRodRules.DefaultKnockback;

    [Range(LightningRodRules.MinElectrifiedSeconds, LightningRodRules.MaxElectrifiedSeconds)]
    [Increment(1)]
    [Slider]
    [DefaultValue(LightningRodRules.DefaultElectrifiedSeconds)]
    public int ElectrifiedSeconds { get; set; } = LightningRodRules.DefaultElectrifiedSeconds;

    [Header("GhostBlockWand")]
    [DefaultValue(true)]
    public bool EnableGhostBlockWand { get; set; } = true;

    [Range(GhostLogic.MinDurationSeconds, GhostLogic.MaxDurationSeconds)]
    [Increment(10)]
    [Slider]
    [DefaultValue(GhostLogic.DurationSeconds)]
    public int DurationSeconds { get; set; } = GhostLogic.DurationSeconds;

    [Range(GhostLogic.MinRadiusTiles, GhostLogic.MaxRadiusTiles)]
    [Increment(1)]
    [Slider]
    [DefaultValue(GhostLogic.RadiusTiles)]
    public int RadiusTiles { get; set; } = GhostLogic.RadiusTiles;

    [Range(GhostLogic.MinMaxRangeTiles, GhostLogic.MaxMaxRangeTiles)]
    [Increment(2)]
    [Slider]
    [DefaultValue(GhostLogic.MaxRangeTiles)]
    public int MaxRangeTiles { get; set; } = GhostLogic.MaxRangeTiles;

    [Header("Lodebreaker")]
    [DefaultValue(true)]
    public bool EnableLodebreaker { get; set; } = true;

    [DefaultValue(OreExcavation.DefaultAutoMine)]
    public bool AutoMine { get; set; } = OreExcavation.DefaultAutoMine;

    [DefaultValue(OreExcavation.DefaultRadius)]
    [Range(OreExcavation.MinRadius, OreExcavation.MaxRadius)]
    [DrawTicks]
    public int Radius { get; set; } = OreExcavation.DefaultRadius;

    [DefaultValue(OreExcavation.DefaultBlocksPerSecond)]
    [Range(OreExcavation.MinBlocksPerSecond, OreExcavation.MaxBlocksPerSecond)]
    [DrawTicks]
    public int BlocksPerSecond { get; set; } = OreExcavation.DefaultBlocksPerSecond;

    [DefaultValue(OreExcavation.DefaultMineActuated)]
    public bool MineActuated { get; set; } = OreExcavation.DefaultMineActuated;
}
