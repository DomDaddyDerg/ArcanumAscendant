
using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class ConstructionConfigurationTests
{
    [Fact]
    public void DefaultMaximumWallThicknessIsFive()
    {
        Assert.Equal(
            5,
            new ConstructionConfig().MaxFortressWallThickness);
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

    [Theory]
    [InlineData(-10, 3)]
    [InlineData(0, 3)]
    [InlineData(12, 12)]
    [InlineData(32, 32)]
    [InlineData(100, 64)]
    public void MaximumHeightIsValidated(
        int configured,
        int expected)
    {
        var config = new ConstructionConfig
        {
            MaxFortressHeight = configured
        };

        config.Validate();

        Assert.Equal(
            expected,
            config.MaxFortressHeight);
    }

    [Theory]
    [InlineData(0, 0, 30, 0.5, 30)]
    [InlineData(100, 30, 30, 0.5, 80)]
    [InlineData(500, 120, 30, 0.5, 280)]
    [InlineData(1000, 350, 30, 0.5, 530)]
    [InlineData(2000, 900, 30, 0.5, 1030)]
    [InlineData(3000, 2200, 30, 0.5, 2200)]
    [InlineData(6000, 900, 30, 0.5, 3030)]
    [InlineData(500, 50, 100, 2.0, 1100)]
    [InlineData(500, 250, 0, 0, 250)]
    public void CalculatesExpectedManaCost(
        int blockCount,
        double originalCost,
        double baseCost,
        double perBlock,
        double expectedCost)
    {
        var config = new ConstructionConfig
        {
            BaseConstructionMana = baseCost,
            ManaPerConstructionBlock = perBlock
        };

        double result = ConstructionManaCalculator.Calculate(
            blockCount,
            originalCost,
            config);

        Assert.Equal(expectedCost, result);
    }

    [Fact]
    public void DefaultManaPricingIsPreserved()
    {
        var config = new ConstructionConfig();

        Assert.Equal(30.0, config.BaseConstructionMana);
        Assert.Equal(0.5, config.ManaPerConstructionBlock);
    }

    [Fact]
    public void NegativeBlockCountIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ConstructionManaCalculator.Calculate(
                -1, 30, new ConstructionConfig()));
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void InvalidOriginalManaCostIsRejected(
        double cost)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ConstructionManaCalculator.Calculate(
                100, cost, new ConstructionConfig()));
    }

    [Fact]
    public void NullConfigurationIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ConstructionManaCalculator.Calculate(
                100, 30, null!));
    }
}
