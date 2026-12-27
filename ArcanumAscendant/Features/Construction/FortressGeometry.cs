using System;

namespace ArcanumAscendant.Features.Construction;

public static class FortressGeometry
{
    public static int CountBlocks(int radius, int height)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(radius, 3);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(radius, 64);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, 64);

        int count = 0;

        for (int y = -1; y <= height; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                for (int z = -radius; z <= radius; z++)
                {
                    double distance = Math.Sqrt(x * x + z * z);

                    if (distance > radius + 0.4 ||
                        distance <= radius - 0.8)
                    {
                        continue;
                    }

                    // Preserve the original entrance.
                    if (y >= 0 && y <= 2 &&
                        Math.Abs(x) <= (y != 2 ? 1 : 0) &&
                        z < 0)
                    {
                        continue;
                    }

                    // Preserve the original battlements.
                    if (y == height && ((x + z) & 1) != 0)
                    {
                        continue;
                    }

                    count++;
                }
            }
        }

        return count;
    }
}
