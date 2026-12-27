using System;

namespace ArcanumAscendant.Features.Construction;

public static class ConstructionManaCalculator
{
    public static double Calculate(
        int blockCount,
        double originalManaCost,
        ConstructionConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentOutOfRangeException.ThrowIfNegative(blockCount);

        if (!double.IsFinite(originalManaCost) ||
            originalManaCost < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(originalManaCost));
        }

        double constructionCost =
            config.BaseConstructionMana +
            blockCount * config.ManaPerConstructionBlock;

        return Math.Max(
            originalManaCost,
            constructionCost);
    }
}