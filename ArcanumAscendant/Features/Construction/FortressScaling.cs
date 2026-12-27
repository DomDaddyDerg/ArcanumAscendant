using System;

namespace ArcanumAscendant.Features.Construction;

public static class FortressScaling
{
    public static int CalculateRadius(
        int originalRadius,
        int originalMinimum,
        int originalMaximum,
        string plan,
        ConstructionConfig config)
    {
        if (!config.Enabled || plan != "fort")
        {
            return Math.Clamp(
                originalRadius,
                originalMinimum,
                originalMaximum
            );
        }

        double scaledRadius = Math.Round(
            originalRadius * config.FortressRadiusMultiplier
        );

        return (int)Math.Clamp(
            scaledRadius,
            originalMinimum,
            config.MaxFortressRadius
        );
    }
}
