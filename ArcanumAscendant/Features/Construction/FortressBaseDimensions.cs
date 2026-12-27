using System;

namespace ArcanumAscendant.Features.Construction;

public static class FortressBaseDimensions
{
    public static (int Radius, int Height) Calculate(
        float level,
        float size)
    {
        if (!float.IsFinite(level) || level <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(level));
        }

        if (!float.IsFinite(size) || size <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(size));
        }

        double effectiveLevel = Math.Min(level, 11f);

        int radius = Scale(
            3.0 + effectiveLevel * 0.9,
            size);

        int height = Scale(
            3.0 + effectiveLevel * 0.5,
            size);

        return (radius, height);
    }

    private static int Scale(double value, float size)
    {
        return Math.Max(
            1,
            (int)Math.Round(value * (double)size));
    }
}