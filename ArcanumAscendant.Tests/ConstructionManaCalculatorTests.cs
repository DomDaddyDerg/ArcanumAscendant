using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class ConstructionManaCalculatorTests
{
    [Theory]
    [InlineData(0, 0, 30)]
    [InlineData(100, 30, 80)]
    [InlineData(500, 120, 280)]
    [InlineData(1000, 350, 530)]
    [InlineData(2000, 900, 1030)]
    [InlineData(3000, 2200, 2200)]
    [InlineData(6000, 900, 3030)]
    public void CalculatesExpectedManaCost(
        int blockCount,
        double originalCost,
        double expectedCost)
    {
        var config = new ConstructionConfig();

        double result = ConstructionManaCalculator.Calculate(
            blockCount,
            originalCost,
            config);

        Assert.Equal(expectedCost, result);
    }

    [Fact]
    public void UsesCustomConfiguration()
    {
        var config = new ConstructionConfig
        {
            BaseConstructionMana = 100,
            ManaPerConstructionBlock = 2.0
        };

        double result = ConstructionManaCalculator.Calculate(
            500, 50, config);

        Assert.Equal(1100, result);
    }

    [Fact]
    public void ZeroPricingPreservesOriginalManaCost()
    {
        var config = new ConstructionConfig
        {
            BaseConstructionMana = 0,
            ManaPerConstructionBlock = 0
        };

        double result = ConstructionManaCalculator.Calculate(
            500, 250, config);

        Assert.Equal(250, result);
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
    public void InvalidOriginalManaCostIsRejected(double cost)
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
