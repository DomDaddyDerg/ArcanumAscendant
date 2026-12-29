
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressBlockPlacementTests
{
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
