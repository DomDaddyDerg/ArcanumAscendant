using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressGeometryTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(12)]
    [InlineData(24)]
    [InlineData(32)]
    [InlineData(64)]
    public void IncreasingHeightAddsOneCompleteWallLayer(
        int radius)
    {
        int shorter = FortressGeometry.CountBlocks(radius, 6);
        int taller = FortressGeometry.CountBlocks(radius, 7);

        int wallLayer = 0;

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                double distance = Math.Sqrt(x * x + z * z);

                if (distance > radius - 0.8 &&
                    distance <= radius + 0.4)
                {
                    wallLayer++;
                }
            }
        }

        Assert.Equal(wallLayer, taller - shorter);
    }

    [Theory]
    [InlineData(2, 6)]
    [InlineData(65, 6)]
    [InlineData(12, 0)]
    [InlineData(12, 65)]
    public void InvalidDimensionsThrow(int radius, int height)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FortressGeometry.CountBlocks(radius, height));
    }

    [Fact]
    public void LargeFortressExceedsOriginalConstructionLimit()
    {
        int blocks = FortressGeometry.CountBlocks(64, 32);

        Assert.True(blocks > 6000);
    }

    [Fact]
    public void IncreasingRadiusIncreasesConstructionCost()
    {
        int small = FortressGeometry.CountBlocks(5, 6);
        int medium = FortressGeometry.CountBlocks(12, 6);
        int large = FortressGeometry.CountBlocks(24, 6);

        Assert.True(small < medium);
        Assert.True(medium < large);
    }
}
