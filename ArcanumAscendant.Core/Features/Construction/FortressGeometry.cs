using System;

namespace ArcanumAscendant.Features.Construction;

public static class FortressGeometry
{
    public const int DefaultWallThickness = 1;
    public const int MaximumWallThickness = 16;

    public static int CountBlocks(
        int radius,
        int height,
        int thickness = DefaultWallThickness)
    {
        ValidateDimensions(radius, height, thickness);

        int count = 0;

        for (int y = -1; y <= height; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int z = -radius; z <= radius; z++)
                {
                    if (ShouldPlaceBlockCore(
                        x, y, z, radius, height, thickness))
                    {
                        count++;
                    }
                }
            }
        }

        return count;
    }

    public static bool ShouldPlaceBlock(
        int x,
        int y,
        int z,
        int radius,
        int height,
        int thickness = DefaultWallThickness)
    {
        ValidateDimensions(radius, height, thickness);

        return ShouldPlaceBlockCore(
            x, y, z, radius, height, thickness);
    }

    private static bool ShouldPlaceBlockCore(
        int x,
        int y,
        int z,
        int radius,
        int height,
        int thickness)
    {
        if (y < -1 || y > height ||
            x < -radius || x > radius ||
            z < -radius || z > radius)
        {
            return false;
        }

        double outerBoundary = radius + 0.4;

        double innerBoundary =
            radius - 0.8 - (thickness - 1);

        double distance = Math.Sqrt(x * x + z * z);

        if (distance > outerBoundary ||
            distance <= innerBoundary)
        {
            return false;
        }

        // Preserve the original entrance through
        // the entire thickness of the wall.
        if (y >= 0 && y <= 2 &&
            Math.Abs(x) <= (y != 2 ? 1 : 0) &&
            z < 0)
        {
            return false;
        }

        // Preserve the original battlement pattern.
        if (y == height && ((x + z) & 1) != 0)
        {
            return false;
        }

        return true;
    }

    private static void ValidateDimensions(
        int radius,
        int height,
        int thickness)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(radius, 3);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(radius, 64);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, 64);

        ArgumentOutOfRangeException.ThrowIfLessThan(
            thickness, DefaultWallThickness);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            thickness, MaximumWallThickness);

        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            thickness, radius - 1);
    }
}