
using System;
using System.Globalization;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressConstructionPlannerTests
{
    private static ConstructionConfig CreateConfig(
        double multiplier = 1.5)
    {
        return new ConstructionConfig
        {
            MaxFortressRadius = 32,
            MaxFortressHeight = 32,
            MaxFortressWallThickness = 5,
            FortressRadiusMultiplier = multiplier,
            MaxConstructionBlocks = 6000
        };
    }

    [Theory]
    [InlineData(5f, null, null, null, 16, 6, 1)]
    [InlineData(5f, "24", null, null, 24, 6, 1)]
    [InlineData(2f, "24", "12", null, 24, 12, 1)]
    [InlineData(5f, "10", "12", "2", 10, 12, 2)]
    [InlineData(5f, "10", "12", "3", 10, 12, 3)]
    [InlineData(5f, "10", "12", "4", 10, 12, 4)]
    [InlineData(5f, "10", "12", "5", 10, 12, 5)]
    [InlineData(5f, null, null, "3", 16, 6, 3)]
    public void PlanPreservesResolvedDimensions(
        float level,
        string? radius,
        string? height,
        string? thickness,
        int expectedRadius,
        int expectedHeight,
        int expectedThickness)
    {
        var plan = FortressConstructionPlanner.Create(
            level,
            1f,
            radius,
            30,
            CreateConfig(2.0),
            height,
            thickness);

        Assert.True(plan.Allowed);
        Assert.Equal(expectedRadius, plan.Radius);
        Assert.Equal(expectedHeight, plan.Height);
        Assert.Equal(expectedThickness, plan.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(
                expectedRadius,
                expectedHeight,
                expectedThickness),
            plan.BlockCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    public void DefaultThicknessPreservesVerifiedPlan(
        string? thickness)
    {
        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "10", 30,
            CreateConfig(), "12", thickness);

        Assert.True(plan.Allowed);
        Assert.Equal(10, plan.Radius);
        Assert.Equal(12, plan.Height);
        Assert.Equal(1, plan.Thickness);
        Assert.Equal(1073, plan.BlockCount);
        Assert.Equal(566.5, plan.RequiredManaCost);
        Assert.Equal(536.5, plan.AdditionalManaCost);
    }

    [Theory]
    [InlineData(5f, "24", null, null, 30, 30, 0.5)]
    [InlineData(2f, "24", "12", null, 100, 30, 0.5)]
    [InlineData(5f, "10", "12", "1", 30, 40, 0.75)]
    [InlineData(5f, "10", "12", "3", 30, 40, 0.75)]
    [InlineData(5f, "10", "12", "5", 30, 40, 0.75)]
    public void ManaCostUsesCompleteGeometry(
        float level,
        string radius,
        string? height,
        string? thickness,
        double originalCost,
        double baseCost,
        double perBlock)
    {
        var config = CreateConfig();
        config.BaseConstructionMana = baseCost;
        config.ManaPerConstructionBlock = perBlock;

        var plan = FortressConstructionPlanner.Create(
            level, 1f, radius, originalCost,
            config, height, thickness);

        Assert.True(plan.Allowed);

        int expectedBlocks = FortressGeometry.CountBlocks(
            plan.Radius,
            plan.Height,
            plan.Thickness);

        Assert.Equal(expectedBlocks, plan.BlockCount);

        double expectedCost =
            baseCost + expectedBlocks * perBlock;

        Assert.Equal(
            expectedCost,
            plan.RequiredManaCost,
            6);

        Assert.Equal(
            expectedCost - originalCost,
            plan.AdditionalManaCost,
            6);
    }

    [Theory]
    [InlineData(5f, "12", null, null, 10000, 1)]
    [InlineData(2f, "5", "3", null, 1000, 1)]
    [InlineData(5f, "10", "12", "3", 10000, 3)]
    public void PreservesHigherOriginalManaCost(
        float level,
        string radius,
        string? height,
        string? thickness,
        double originalCost,
        int expectedThickness)
    {
        var plan = FortressConstructionPlanner.Create(
            level, 1f, radius, originalCost,
            CreateConfig(), height, thickness);

        Assert.True(plan.Allowed);
        Assert.Equal(expectedThickness, plan.Thickness);
        Assert.Equal(originalCost, plan.RequiredManaCost);
        Assert.Equal(0.0, plan.AdditionalManaCost);
    }

    [Theory]
    // Invalid radius
    [InlineData("2", null, null)]
    [InlineData("33", null, null)]
    [InlineData("invalid", null, null)]
    [InlineData("-12", null, null)]

    // Invalid height
    [InlineData("12", "2", null)]
    [InlineData("12", "33", null)]
    [InlineData("12", "invalid", null)]

    // Invalid thickness
    [InlineData("10", "12", "0")]
    [InlineData("10", "12", "6")]
    [InlineData("10", "12", "-1")]
    [InlineData("10", "12", "invalid")]
    public void InvalidDimensionsProduceRejectedPlan(
        string radius,
        string? height,
        string? thickness)
    {
        double originalCost =
            height != null && thickness == null
                ? 100
                : 30;

        float level =
            height != null && thickness == null
                ? 2f
                : 5f;

        var plan = FortressConstructionPlanner.Create(
            level, 1f, radius, originalCost,
            CreateConfig(), height, thickness);

        Assert.False(plan.Allowed);
        Assert.NotNull(plan.RejectionReason);
        Assert.Equal(originalCost, plan.OriginalManaCost);
        Assert.Equal(0.0, plan.RequiredManaCost);
        Assert.Equal(0.0, plan.AdditionalManaCost);
    }

    [Theory]
    [InlineData(5f, "24", null, null, 30, 100, 24, 6, 1)]
    [InlineData(2f, "24", "12", null, 100, 500, 24, 12, 1)]
    [InlineData(5f, "10", "12", "3", 30, 1073, 10, 12, 3)]
    public void BudgetRejectionPreservesDimensions(
        float level,
        string radius,
        string? height,
        string? thickness,
        double originalCost,
        int budget,
        int expectedRadius,
        int expectedHeight,
        int expectedThickness)
    {
        var config = CreateConfig();
        config.MaxConstructionBlocks = budget;

        var plan = FortressConstructionPlanner.Create(
            level, 1f, radius, originalCost,
            config, height, thickness);

        Assert.False(plan.Allowed);
        Assert.Equal(expectedRadius, plan.Radius);
        Assert.Equal(expectedHeight, plan.Height);
        Assert.Equal(expectedThickness, plan.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(
                expectedRadius,
                expectedHeight,
                expectedThickness),
            plan.BlockCount);

        Assert.True(plan.BlockCount > budget);
        Assert.Equal(0.0, plan.RequiredManaCost);
        Assert.Equal(0.0, plan.AdditionalManaCost);

        Assert.Contains(
            "construction limit",
            plan.RejectionReason!);
    }

    [Theory]
    [InlineData("24", null, null)]
    [InlineData("10", "12", "3")]
    public void OriginalManaCostDoesNotChangeDimensions(
        string radius,
        string? height,
        string? thickness)
    {
        var config = CreateConfig();

        var first = FortressConstructionPlanner.Create(
            5f, 1f, radius, 30,
            config, height, thickness);

        var second = FortressConstructionPlanner.Create(
            5f, 1f, radius, 10000,
            config, height, thickness);

        Assert.True(first.Allowed);
        Assert.True(second.Allowed);

        Assert.Equal(first.Radius, second.Radius);
        Assert.Equal(first.Height, second.Height);
        Assert.Equal(first.Thickness, second.Thickness);
        Assert.Equal(first.BlockCount, second.BlockCount);
    }

    [Fact]
    public void IncreasingHeightIncreasesRequiredMana()
    {
        var config = CreateConfig();

        var shorter = FortressConstructionPlanner.Create(
            2f, 1f, "12", 100, config, "3");

        var taller = FortressConstructionPlanner.Create(
            2f, 1f, "12", 100, config, "12");

        Assert.True(shorter.Allowed);
        Assert.True(taller.Allowed);

        Assert.True(taller.BlockCount > shorter.BlockCount);

        Assert.True(
            taller.RequiredManaCost >
            shorter.RequiredManaCost);
    }

    [Fact]
    public void IncreasingThicknessIncreasesRequiredMana()
    {
        var config = CreateConfig();

        var previous = FortressConstructionPlanner.Create(
            5f, 1f, "10", 30, config, "12", "1");

        Assert.True(previous.Allowed);

        for (int thickness = 2; thickness <= 5; thickness++)
        {
            var current = FortressConstructionPlanner.Create(
                5f, 1f, "10", 30, config, "12",
                thickness.ToString(
                    CultureInfo.InvariantCulture));

            Assert.True(current.Allowed);

            Assert.True(
                current.BlockCount > previous.BlockCount);

            Assert.True(
                current.RequiredManaCost >
                previous.RequiredManaCost);

            Assert.Equal(previous.Radius, current.Radius);
            Assert.Equal(previous.Height, current.Height);

            previous = current;
        }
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
                CreateConfig()));
    }
}
