using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressBaseDimensionsTests
{
    [Theory]
    [InlineData(1f, 1f, 4, 4)]
    [InlineData(5f, 1f, 8, 6)]
    [InlineData(10f, 1f, 12, 8)]
    [InlineData(11f, 1f, 13, 8)]
    [InlineData(12f, 1f, 13, 8)]
    [InlineData(11f, 2.1f, 27, 18)]
    [InlineData(5f, 0.5f, 4, 3)]
    public void CalculatesOriginalDimensions(
        float level,
        float size,
        int expectedRadius,
        int expectedHeight)
    {
        var result = FortressBaseDimensions.Calculate(
            level, size);

        Assert.Equal(expectedRadius, result.Radius);
        Assert.Equal(expectedHeight, result.Height);
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(-1f, 1f)]
    [InlineData(float.NaN, 1f)]
    [InlineData(float.PositiveInfinity, 1f)]
    [InlineData(1f, 0f)]
    [InlineData(1f, -1f)]
    [InlineData(1f, float.NaN)]
    [InlineData(1f, float.PositiveInfinity)]
    public void RejectsInvalidInputs(
        float level,
        float size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FortressBaseDimensions.Calculate(level, size));
    }
}