using System;

namespace ArcanumAscendant.Features.Construction;

public sealed class ConstructionConfig
{
    public bool Enabled { get; set; } = true;

    public int MaxFortressRadius { get; set; } = 32;

    public int MaxFortressHeight { get; set; } = 32;

    public int MaxFortressWallThickness { get; set; } = 5;

    public double FortressRadiusMultiplier { get; set; } = 1.5;

    public int MaxConstructionBlocks { get; set; } = 6000;

    public double BaseConstructionMana { get; set; } = 30.0;

    public double ManaPerConstructionBlock { get; set; } = 0.5;

    public void Validate()
    {
        MaxFortressRadius = Math.Clamp(
            MaxFortressRadius, 3, 64);

        MaxFortressHeight = Math.Clamp(
            MaxFortressHeight, 3, 64);

        MaxFortressWallThickness = Math.Clamp(
            MaxFortressWallThickness,
            FortressGeometry.DefaultWallThickness,
            FortressGeometry.MaximumWallThickness);

        if (!double.IsFinite(FortressRadiusMultiplier))
        {
            FortressRadiusMultiplier = 1.5;
        }

        if (!double.IsFinite(BaseConstructionMana))
        {
            BaseConstructionMana = 30.0;
        }

        if (!double.IsFinite(ManaPerConstructionBlock))
        {
            ManaPerConstructionBlock = 0.5;
        }

        BaseConstructionMana = Math.Clamp(
            BaseConstructionMana, 0.0, 10000.0);

        ManaPerConstructionBlock = Math.Clamp(
            ManaPerConstructionBlock, 0.0, 100.0);

        FortressRadiusMultiplier = Math.Clamp(
            FortressRadiusMultiplier, 1.0, 5.0);

        MaxConstructionBlocks = Math.Clamp(
            MaxConstructionBlocks, 100, 6000);
    }
}