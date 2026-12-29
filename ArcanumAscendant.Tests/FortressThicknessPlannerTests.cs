
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressThicknessPlannerTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    public void DefaultThicknessPreservesExistingPlan(
        string? requestedThickness)
    {
        var plan = FortressConstructionPlanner.Create(
            5f,
            1f,
            "10",
            30,
            new ConstructionConfig(),
            "12",
            requestedThickness);

        Assert.True(plan.Allowed);
        Assert.Equal(10, plan.Radius);
        Assert.Equal(12, plan.Height);
        Assert.Equal(1, plan.Thickness);
        Assert.Equal(1073, plan.BlockCount);
        Assert.Equal(566.5, plan.RequiredManaCost);
        Assert.Equal(536.5, plan.AdditionalManaCost);
    }

    [Theory]
    [InlineData("2", 2)]
    [InlineData("3", 3)]
    [InlineData("4", 4)]
    [InlineData("5", 5)]
    public void ExplicitThicknessIsPreservedInPlan(
        string requestedThickness,
        int expected)
    {
        var plan = FortressConstructionPlanner.Create(
            5f,
            1f,
            "10",
            30,
            new ConstructionConfig(),
            "12",
            requestedThickness);

        Assert.True(plan.Allowed);
        Assert.Equal(10, plan.Radius);
        Assert.Equal(12, plan.Height);
        Assert.Equal(expected, plan.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(10, 12, expected),
            plan.BlockCount);
    }

    [Fact]
    public void IncreasingThicknessIncreasesRequiredMana()
    {
        var config = new ConstructionConfig();

        var previous = FortressConstructionPlanner.Create(
            5f, 1f, "10", 30, config, "12", "1");

        Assert.True(previous.Allowed);

        for (int thickness = 2; thickness <= 5; thickness++)
        {
            var current = FortressConstructionPlanner.Create(
                5f,
                1f,
                "10",
                30,
                config,
                "12",
                thickness.ToString(
                    System.Globalization.CultureInfo.InvariantCulture));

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

    [Theory]
    [InlineData("1")]
    [InlineData("3")]
    [InlineData("5")]
    public void ManaCostUsesFullThicknessBlockCount(
        string thickness)
    {
        var config = new ConstructionConfig
        {
            BaseConstructionMana = 40,
            ManaPerConstructionBlock = 0.75
        };

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "10", 30, config, "12", thickness);

        Assert.True(plan.Allowed);

        double expected =
            40 + plan.BlockCount * 0.75;

        Assert.Equal(expected, plan.RequiredManaCost);
        Assert.Equal(expected - 30, plan.AdditionalManaCost);
    }

    [Fact]
    public void HigherOriginalManaCostIsPreserved()
    {
        var plan = FortressConstructionPlanner.Create(
            5f,
            1f,
            "10",
            10000,
            new ConstructionConfig(),
            "12",
            "3");

        Assert.True(plan.Allowed);
        Assert.Equal(3, plan.Thickness);
        Assert.Equal(10000, plan.RequiredManaCost);
        Assert.Equal(0, plan.AdditionalManaCost);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("6")]
    [InlineData("-1")]
    [InlineData("invalid")]
    public void InvalidThicknessProducesRejectedPlan(
        string thickness)
    {
        var plan = FortressConstructionPlanner.Create(
            5f,
            1f,
            "10",
            30,
            new ConstructionConfig(),
            "12",
            thickness);

        Assert.False(plan.Allowed);
        Assert.NotNull(plan.RejectionReason);
        Assert.Equal(30, plan.OriginalManaCost);
        Assert.Equal(0, plan.RequiredManaCost);
        Assert.Equal(0, plan.AdditionalManaCost);
    }

    [Fact]
    public void ThicknessBudgetRejectionPreservesDimensions()
    {
        var config = new ConstructionConfig
        {
            MaxConstructionBlocks = 1073
        };

        var plan = FortressConstructionPlanner.Create(
            5f, 1f, "10", 30, config, "12", "3");

        Assert.False(plan.Allowed);
        Assert.Equal(10, plan.Radius);
        Assert.Equal(12, plan.Height);
        Assert.Equal(3, plan.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(10, 12, 3),
            plan.BlockCount);

        Assert.Equal(0, plan.RequiredManaCost);
        Assert.Equal(0, plan.AdditionalManaCost);

        Assert.Contains(
            "construction limit",
            plan.RejectionReason!);
    }

    [Fact]
    public void ThicknessWorksWithAutomaticDimensions()
    {
        var config = new ConstructionConfig
        {
            FortressRadiusMultiplier = 2.0
        };

        var plan = FortressConstructionPlanner.Create(
            5f,
            1f,
            null,
            30,
            config,
            requestedThickness: "3");

        Assert.True(plan.Allowed);
        Assert.Equal(16, plan.Radius);
        Assert.Equal(6, plan.Height);
        Assert.Equal(3, plan.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(16, 6, 3),
            plan.BlockCount);
    }

    [Fact]
    public void OriginalManaCostDoesNotChangeThickness()
    {
        var config = new ConstructionConfig();

        var first = FortressConstructionPlanner.Create(
            5f, 1f, "10", 30, config, "12", "3");

        var second = FortressConstructionPlanner.Create(
            5f, 1f, "10", 10000, config, "12", "3");

        Assert.True(first.Allowed);
        Assert.True(second.Allowed);

        Assert.Equal(first.Radius, second.Radius);
        Assert.Equal(first.Height, second.Height);
        Assert.Equal(first.Thickness, second.Thickness);
        Assert.Equal(first.BlockCount, second.BlockCount);
    }
}
