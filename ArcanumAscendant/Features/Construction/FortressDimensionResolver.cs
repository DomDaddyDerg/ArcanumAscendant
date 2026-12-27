using System;
using System.Globalization;

namespace ArcanumAscendant.Features.Construction;

public static class FortressDimensionResolver
{
    public static FortressDimensions Resolve(
        int originalRadius,
        int originalHeight,
        string? requestedRadius,
        ConstructionConfig config)
    {
        int radius;

        if (!string.IsNullOrEmpty(requestedRadius))
        {
            if (!int.TryParse(
                requestedRadius,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out radius))
            {
                return Reject(
                    "The requested fortress radius is invalid.");
            }

            if (radius < 3)
            {
                return Reject(
                    "The minimum fortress radius is 3 blocks.");
            }

            if (radius > config.MaxFortressRadius)
            {
                return Reject(
                    $"The requested radius of {radius} exceeds " +
                    $"the server limit of {config.MaxFortressRadius}.");
            }
        }
        else
        {
            radius = FortressScaling.CalculateRadius(
                originalRadius,
                3,
                18,
                "fort",
                config);
        }

        int height = originalHeight;

        if (height < 1 || height > 64)
        {
            return Reject(
                "The calculated fortress height is invalid.");
        }

        int blockCount = FortressGeometry.CountBlocks(
            radius,
            height);

        if (blockCount > config.MaxConstructionBlocks)
        {
            return new FortressDimensions(
                false,
                radius,
                height,
                blockCount,
                $"The fortress requires {blockCount:N0} blocks, " +
                $"exceeding the construction limit of " +
                $"{config.MaxConstructionBlocks:N0} blocks.");
        }

        return new FortressDimensions(
            true,
            radius,
            height,
            blockCount);
    }

    private static FortressDimensions Reject(string reason)
    {
        return new FortressDimensions(
            false,
            0,
            0,
            0,
            reason);
    }
}