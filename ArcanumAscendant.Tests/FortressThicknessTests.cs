
using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressThicknessTests
{
    [Theory]
    [InlineData(5, 3, 173)]
    [InlineData(5, 8, 373)]
    [InlineData(12, 3, 393)]
    [InlineData(12, 8, 833)]
    [InlineData(10, 12, 1073)]
    [InlineData(24, 3, 817)]
    public void DefaultThicknessPreservesVerifiedGeometry(
        int radius,
        int height,
        int expected)
    {
        Assert.Equal(
            expected,
            FortressGeometry.CountBlocks(radius, height));

        Assert.Equal(
            expected,
            FortressGeometry.CountBlocks(radius, height, 1));
    }

    [Theory]
    [InlineData(5, 6)]
    [InlineData(12, 8)]
    [InlineData(24, 12)]
    [InlineData(32, 16)]
    public void IncreasingThicknessIncreasesBlockCount(
        int radius,
        int height)
    {
        int previous = FortressGeometry.CountBlocks(
            radius, height, 1);

        for (int thickness = 2; thickness <= 4; thickness++)
        {
            int current = FortressGeometry.CountBlocks(
                radius, height, thickness);

            Assert.True(current > previous);

            previous = current;
        }
    }

    [Theory]
    [InlineData(5, 6, 0)]
    [InlineData(5, 6, -1)]
    [InlineData(5, 6, 5)]
    [InlineData(3, 6, 3)]
    [InlineData(64, 6, 17)]
    public void InvalidThicknessThrows(
        int radius,
        int height,
        int thickness)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FortressGeometry.CountBlocks(
                radius, height, thickness));
    }

    [Theory]
    [InlineData(3, 6, 2)]
    [InlineData(5, 6, 4)]
    [InlineData(64, 6, 16)]
    public void MaximumValidThicknessIsAccepted(
        int radius,
        int height,
        int thickness)
    {
        int blocks = FortressGeometry.CountBlocks(
            radius, height, thickness);

        Assert.True(blocks > 0);
    }

    [Theory]
    [InlineData(5, 2)]
    [InlineData(12, 3)]
    [InlineData(24, 5)]
    [InlineData(64, 16)]
    public void IncreasingHeightAddsCompleteThickWallLayer(
        int radius,
        int thickness)
    {
        int shorter = FortressGeometry.CountBlocks(
            radius, 6, thickness);

        int taller = FortressGeometry.CountBlocks(
            radius, 7, thickness);

        int expectedLayer = 0;

        double innerBoundary =
            radius - 0.8 - (thickness - 1);

        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                double distance = Math.Sqrt(x * x + z * z);

                if (distance > innerBoundary &&
                    distance <= radius + 0.4)
                {
                    expectedLayer++;
                }
            }
        }

        Assert.Equal(expectedLayer, taller - shorter);
    }

    [Fact]
    public void ThickWallsCanExceedConstructionBudget()
    {
        int blocks = FortressGeometry.CountBlocks(
            24, 32, 5);

        Assert.True(blocks > 6000);
    }
}