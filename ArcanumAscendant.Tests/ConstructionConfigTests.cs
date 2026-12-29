
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class ConstructionConfigTests
{
    [Fact]
    public void DefaultMaximumWallThicknessIsFive()
    {
        var config = new ConstructionConfig();

        Assert.Equal(5, config.MaxFortressWallThickness);
    }

    [Theory]
    [InlineData(-100, 1)]
    [InlineData(-1, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(3, 3)]
    [InlineData(5, 5)]
    [InlineData(10, 10)]
    [InlineData(16, 16)]
    [InlineData(17, 16)]
    [InlineData(100, 16)]
    [InlineData(int.MinValue, 1)]
    [InlineData(int.MaxValue, 16)]
    public void MaximumWallThicknessIsValidated(
        int configured,
        int expected)
    {
        var config = new ConstructionConfig
        {
            MaxFortressWallThickness = configured
        };

        config.Validate();

        Assert.Equal(
            expected,
            config.MaxFortressWallThickness);
    }

    [Fact]
    public void DefaultWallThicknessRemainsOne()
    {
        var dimensions = new FortressDimensions(
            true,
            10,
            12,
            1073);

        Assert.Equal(1, dimensions.Thickness);
    }

    [Fact]
    public void DimensionsPreserveExplicitThickness()
    {
        var dimensions = new FortressDimensions(
            true,
            10,
            12,
            2000,
            Thickness: 3);

        Assert.Equal(3, dimensions.Thickness);
    }

    [Fact]
    public void ExistingRejectionConstructorRemainsCompatible()
    {
        var dimensions = new FortressDimensions(
            false,
            0,
            0,
            0,
            "Construction refused.");

        Assert.False(dimensions.Allowed);

        Assert.Equal(
            "Construction refused.",
            dimensions.RejectionReason);

        Assert.Equal(1, dimensions.Thickness);
    }
}
