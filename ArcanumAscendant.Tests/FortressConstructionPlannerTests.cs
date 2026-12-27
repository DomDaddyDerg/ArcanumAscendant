using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressConstructionPlannerTests
{
    [Fact]
    public void AutomaticRadiusUsesConfiguredMultiplier()
    {
        var config = new ConstructionConfig
        {
            MaxFortressRadius = 32,
            FortressRadiusMultiplier = 2.0
        };

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, null, 30, config);

        Assert.True(plan.Allowed);
        Assert.Equal(16, plan.Radius);
        Assert.Equal(6, plan.Height);
    }

    [Fact]
    public void ExplicitRadiusOverridesMultiplier()
    {
        var config = new ConstructionConfig
        {
            MaxFortressRadius = 32,
            FortressRadiusMultiplier = 2.0
        };

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "24", 30, config);

        Assert.True(plan.Allowed);
        Assert.Equal(24, plan.Radius);
        Assert.Equal(6, plan.Height);
    }

    [Fact]
    public void CalculatesExpectedBlockCount()
    {
        var config = new ConstructionConfig();

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "24", 30, config);

        Assert.True(plan.Allowed);

        Assert.Equal(
            FortressGeometry.CountBlocks(24, 6),
            plan.BlockCount);
    }

    [Fact]
    public void CalculatesRequiredMana()
    {
        var config = new ConstructionConfig
        {
            BaseConstructionMana = 30,
            ManaPerConstructionBlock = 0.5
        };

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "24", 30, config);

        Assert.True(plan.Allowed);

        double expected =
            30 + plan.BlockCount * 0.5;

        Assert.Equal(expected, plan.RequiredManaCost);
        Assert.Equal(expected - 30, plan.AdditionalManaCost);
    }

    [Fact]
    public void PreservesHigherOriginalManaCost()
    {
        var config = new ConstructionConfig();

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "12", 10000, config);

        Assert.True(plan.Allowed);
        Assert.Equal(10000, plan.RequiredManaCost);
        Assert.Equal(0, plan.AdditionalManaCost);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("33")]
    [InlineData("invalid")]
    [InlineData("-12")]
    public void RejectsInvalidRequestedRadius(string radius)
    {
        var config = new ConstructionConfig
        {
            MaxFortressRadius = 32
        };

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, radius, 30, config);

        Assert.False(plan.Allowed);
        Assert.NotNull(plan.RejectionReason);
        Assert.Equal(0, plan.RequiredManaCost);
        Assert.Equal(0, plan.AdditionalManaCost);
    }

    [Fact]
    public void RejectsConstructionExceedingBlockBudget()
    {
        var config = new ConstructionConfig
        {
            MaxConstructionBlocks = 100
        };

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "24", 30, config);

        Assert.False(plan.Allowed);
        Assert.True(plan.BlockCount > 100);
        Assert.NotNull(plan.RejectionReason);
        Assert.Equal(0, plan.AdditionalManaCost);
    }

    [Fact]
    public void ManaCostDoesNotChangeDimensions()
    {
        var config = new ConstructionConfig();

        var first = FortressConstructionPlanner.Create(
            5f, 1f, "24", 30, config);

        var second = FortressConstructionPlanner.Create(
            5f, 1f, "24", 10000, config);

        Assert.True(first.Allowed);
        Assert.True(second.Allowed);

        Assert.Equal(first.Radius, second.Radius);
        Assert.Equal(first.Height, second.Height);
        Assert.Equal(first.BlockCount, second.BlockCount);
    }

    [Fact]
    public void RejectsNullConfiguration()
    {
        Assert.Throws<ArgumentNullException>(() =>
            FortressConstructionPlanner.Create(
                5f, 1f, "24", 30, null!));
    }

    [Theory]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void RejectsInvalidOriginalManaCost(double cost)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FortressConstructionPlanner.Create(
                5f, 1f, "24", cost,
                new ConstructionConfig()));
    }
}