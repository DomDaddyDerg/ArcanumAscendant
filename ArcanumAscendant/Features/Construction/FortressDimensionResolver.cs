
using System;
using System.Globalization;

namespace ArcanumAscendant.Features.Construction;

public static class FortressDimensionResolver
{
    public static FortressDimensions Resolve(
        int originalRadius,
        int originalHeight,
        string? requestedRadius,
        ConstructionConfig config,
        string? requestedHeight = null,
        string? requestedThickness = null)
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

        int height;

        if (!string.IsNullOrEmpty(requestedHeight))
        {
            if (!int.TryParse(
                requestedHeight,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out height))
            {
                return Reject(
                    "The requested fortress height is invalid.");
            }

            if (height < 3)
            {
                return Reject(
                    "The minimum fortress height is 3 blocks.");
            }

            if (height > config.MaxFortressHeight)
            {
                return Reject(
                    $"The requested height of {height} exceeds " +
                    $"the server limit of {config.MaxFortressHeight}.");
            }
        }
        else
        {
            if (originalHeight < 1 || originalHeight > 64)
            {
                return Reject(
                    "The calculated fortress height is invalid.");
            }

            height = Math.Min(
                originalHeight,
                config.MaxFortressHeight);
        }

        int thickness = FortressGeometry.DefaultWallThickness;

        if (!string.IsNullOrEmpty(requestedThickness))
        {
            if (!int.TryParse(
                requestedThickness,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out thickness))
            {
                return Reject(
                    "The requested fortress wall thickness is invalid.");
            }

            if (thickness < FortressGeometry.DefaultWallThickness)
            {
                return Reject(
                    "The minimum fortress wall thickness is 1 block.");
            }

            int serverMaximum = Math.Min(
                config.MaxFortressWallThickness,
                FortressGeometry.MaximumWallThickness);

            if (thickness > serverMaximum)
            {
                return Reject(
                    $"The requested wall thickness of {thickness} exceeds " +
                    $"the server limit of {serverMaximum}.");
            }

            int radiusMaximum = radius - 1;

            if (thickness > radiusMaximum)
            {
                return Reject(
                    $"A fortress with a radius of {radius} blocks " +
                    $"cannot have walls thicker than " +
                    $"{radiusMaximum} blocks.");
            }
        }

        int blockCount = FortressGeometry.CountBlocks(
            radius,
            height,
            thickness);

        if (blockCount > config.MaxConstructionBlocks)
        {
            return new FortressDimensions(
                false,
                radius,
                height,
                blockCount,
                $"The fortress requires {blockCount:N0} blocks, " +
                $"exceeding the construction limit of " +
                $"{config.MaxConstructionBlocks:N0} blocks.",
                Thickness: thickness);
        }

        return new FortressDimensions(
            true,
            radius,
            height,
            blockCount,
            Thickness: thickness);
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
