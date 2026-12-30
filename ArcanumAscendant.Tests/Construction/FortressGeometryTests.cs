using ArcanumAscendant.Features.Construction;
using System;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressGeometryTests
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
    [InlineData(3, 1)]
    [InlineData(5, 1)]
    [InlineData(12, 1)]
    [InlineData(24, 1)]
    [InlineData(32, 1)]
    [InlineData(64, 1)]
    [InlineData(5, 2)]
    [InlineData(12, 3)]
    [InlineData(24, 5)]
    [InlineData(64, 16)]
    public void IncreasingHeightAddsCompleteWallLayer(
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
                double distance =
                    Math.Sqrt(x * x + z * z);

                if (distance > innerBoundary &&
                    distance <= radius + 0.4)
                {
                    expectedLayer++;
                }
            }
        }

        Assert.Equal(expectedLayer, taller - shorter);

        if (thickness == 1)
        {
            Assert.Equal(
                shorter,
                FortressGeometry.CountBlocks(radius, 6));

            Assert.Equal(
                taller,
                FortressGeometry.CountBlocks(radius, 7));
        }
    }

    [Theory]
    [InlineData(2, 6, 1)]
    [InlineData(65, 6, 1)]
    [InlineData(12, 0, 1)]
    [InlineData(12, 65, 1)]
    [InlineData(5, 6, 0)]
    [InlineData(5, 6, -1)]
    [InlineData(5, 6, 5)]
    [InlineData(3, 6, 3)]
    [InlineData(64, 6, 17)]
    public void InvalidDimensionsThrow(
        int radius,
        int height,
        int thickness)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FortressGeometry.CountBlocks(
                radius, height, thickness));

        if (thickness == 1)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FortressGeometry.CountBlocks(
                    radius, height));
        }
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
        Assert.True(
            FortressGeometry.CountBlocks(
                radius, height, thickness) > 0);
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
    [InlineData(64, 32, 1)]
    [InlineData(24, 32, 5)]
    public void LargeFortressExceedsConstructionBudget(
        int radius,
        int height,
        int thickness)
    {
        Assert.True(
            FortressGeometry.CountBlocks(
                radius, height, thickness) > 6000);
    }

    [Fact]
    public void IncreasingRadiusIncreasesBlockCount()
    {
        int small = FortressGeometry.CountBlocks(5, 6);
        int medium = FortressGeometry.CountBlocks(12, 6);
        int large = FortressGeometry.CountBlocks(24, 6);

        Assert.True(small < medium);
        Assert.True(medium < large);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void EntranceRemainsClearThroughEntireWall(
        int thickness)
    {
        const int radius = 10;
        const int height = 12;

        for (int z = -radius; z < 0; z++)
        {
            for (int x = -1; x <= 1; x++)
            {
                for (int y = 0; y <= 1; y++)
                {
                    Assert.False(
                        FortressGeometry.ShouldPlaceBlock(
                            x, y, z,
                            radius, height, thickness));
                }
            }

            Assert.False(
                FortressGeometry.ShouldPlaceBlock(
                    0, 2, z,
                    radius, height, thickness));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void EntranceFoundationRemainsIntact(
        int thickness)
    {
        Assert.True(
            FortressGeometry.ShouldPlaceBlock(
                0, -1, -10,
                10, 12, thickness));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void WallAboveEntranceRemainsIntact(
        int thickness)
    {
        Assert.True(
            FortressGeometry.ShouldPlaceBlock(
                0, 3, -10,
                10, 12, thickness));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void OppositeWallRemainsIntact(
        int thickness)
    {
        Assert.True(
            FortressGeometry.ShouldPlaceBlock(
                0, 0, 10,
                10, 12, thickness));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void FortressCenterRemainsEmpty(
        int thickness)
    {
        for (int y = -1; y <= 12; y++)
        {
            Assert.False(
                FortressGeometry.ShouldPlaceBlock(
                    0, y, 0,
                    10, 12, thickness));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void ThicknessDoesNotExpandOuterFootprint(
        int thickness)
    {
        Assert.False(
            FortressGeometry.ShouldPlaceBlock(
                11, 5, 0,
                10, 12, thickness));

        Assert.False(
            FortressGeometry.ShouldPlaceBlock(
                10, 5, 10,
                10, 12, thickness));

        Assert.True(
            FortressGeometry.ShouldPlaceBlock(
                10, 5, 0,
                10, 12, thickness));
    }

    [Fact]
    public void IncreasingThicknessExpandsWallInward()
    {
        Assert.False(
            FortressGeometry.ShouldPlaceBlock(
                8, 5, 0, 10, 12, 1));

        Assert.False(
            FortressGeometry.ShouldPlaceBlock(
                8, 5, 0, 10, 12, 2));

        Assert.True(
            FortressGeometry.ShouldPlaceBlock(
                8, 5, 0, 10, 12, 3));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void BattlementsPreserveAlternatingPattern(
        int thickness)
    {
        Assert.True(
            FortressGeometry.ShouldPlaceBlock(
                10, 12, 0,
                10, 12, thickness));

        Assert.False(
            FortressGeometry.ShouldPlaceBlock(
                10, 12, 1,
                10, 12, thickness));

        Assert.True(
            FortressGeometry.ShouldPlaceBlock(
                10, 11, 1,
                10, 12, thickness));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    public void BlocksOutsideVerticalBoundsAreExcluded(
        int thickness)
    {
        Assert.False(
            FortressGeometry.ShouldPlaceBlock(
                10, -2, 0,
                10, 12, thickness));

        Assert.False(
            FortressGeometry.ShouldPlaceBlock(
                10, 13, 0,
                10, 12, thickness));
    }
}
