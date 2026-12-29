
using System;

namespace ArcanumAscendant.Features.Construction;

public static class FortressConstructionPlanner
{
    public static FortressConstructionPlan Create(
        float level,
        float size,
        string? requestedRadius,
        double originalManaCost,
        ConstructionConfig config,
        string? requestedHeight = null,
        string? requestedThickness = null)
    {
        ArgumentNullException.ThrowIfNull(config);

        if (!double.IsFinite(originalManaCost) ||
            originalManaCost < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(originalManaCost));
        }

        var original = FortressBaseDimensions.Calculate(
            level,
            size);

        FortressDimensions dimensions =
            FortressDimensionResolver.Resolve(
                original.Radius,
                original.Height,
                requestedRadius,
                config,
                requestedHeight,
                requestedThickness);

        if (!dimensions.Allowed)
        {
            return new FortressConstructionPlan(
                false,
                dimensions.Radius,
                dimensions.Height,
                dimensions.BlockCount,
                originalManaCost,
                0.0,
                dimensions.RejectionReason,
                Thickness: dimensions.Thickness);
        }

        double requiredMana =
            ConstructionManaCalculator.Calculate(
                dimensions.BlockCount,
                originalManaCost,
                config);

        return new FortressConstructionPlan(
            true,
            dimensions.Radius,
            dimensions.Height,
            dimensions.BlockCount,
            originalManaCost,
            requiredMana,
            Thickness: dimensions.Thickness);
    }
}