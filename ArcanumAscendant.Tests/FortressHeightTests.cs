
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public class FortressHeightTests
{
    private static ConstructionConfig CreateConfig()
    {
        return new ConstructionConfig
        {
            MaxFortressRadius = 32,
            MaxFortressHeight = 32,
            FortressRadiusMultiplier = 3.0,
            MaxConstructionBlocks = 6000
        };
    }

    [Theory]
    [InlineData("3", 3)]
    [InlineData("12", 12)]
    [InlineData("24", 24)]
    [InlineData("32", 32)]
    public void ExplicitHeightIsRespected(
        string requestedHeight,
        int expectedHeight)
    {
        var result = FortressDimensionResolver.Resolve(
            4, 3, "5", CreateConfig(), requestedHeight);

        Assert.True(result.Allowed);
        Assert.Equal(5, result.Radius);
        Assert.Equal(expectedHeight, result.Height);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(8)]
    [InlineData(18)]
    public void AutomaticHeightIsPreserved(int originalHeight)
    {
        var result = FortressDimensionResolver.Resolve(
            4, originalHeight, "5", CreateConfig());

        Assert.True(result.Allowed);
        Assert.Equal(originalHeight, result.Height);
    }

    [Fact]
    public void AutomaticHeightRespectsServerLimit()
    {
        var config = CreateConfig();
        config.MaxFortressHeight = 8;

        var result = FortressDimensionResolver.Resolve(
            4, 12, "5", config);

        Assert.True(result.Allowed);
        Assert.Equal(8, result.Height);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("-5")]
    [InlineData("33")]
    [InlineData("65")]
    [InlineData("twelve")]
    [InlineData("12.5")]
    [InlineData("999999999999")]
    public void InvalidExplicitHeightIsRejected(
        string requestedHeight)
    {
        var result = FortressDimensionResolver.Resolve(
            4, 3, "5", CreateConfig(), requestedHeight);

        Assert.False(result.Allowed);
        Assert.NotNull(result.RejectionReason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65)]
    public void InvalidAutomaticHeightIsRejected(
        int originalHeight)
    {
        var result = FortressDimensionResolver.Resolve(
            4, originalHeight, "5", CreateConfig());

        Assert.False(result.Allowed);
    }

    [Fact]
    public void ExplicitHeightWorksWithAutomaticRadius()
    {
        var result = FortressDimensionResolver.Resolve(
            4, 3, null, CreateConfig(), "12");

        Assert.True(result.Allowed);
        Assert.Equal(12, result.Radius);
        Assert.Equal(12, result.Height);
    }

    [Fact]
    public void CombinedDimensionsDetermineBlockCount()
    {
        var result = FortressDimensionResolver.Resolve(
            4, 3, "24", CreateConfig(), "12");

        Assert.True(result.Allowed);
        Assert.Equal(24, result.Radius);
        Assert.Equal(12, result.Height);

        Assert.Equal(
            FortressGeometry.CountBlocks(24, 12),
            result.BlockCount);
    }

    [Fact]
    public void IncreasedHeightIncreasesBlockCount()
    {
        var config = CreateConfig();

        var shorter = FortressDimensionResolver.Resolve(
            4, 3, "12", config, "3");

        var taller = FortressDimensionResolver.Resolve(
            4, 3, "12", config, "12");

        Assert.True(shorter.Allowed);
        Assert.True(taller.Allowed);
        Assert.True(taller.BlockCount > shorter.BlockCount);
    }

    [Fact]
    public void CombinedDimensionsRespectBlockBudget()
    {
        var config = CreateConfig();
        config.MaxConstructionBlocks = 500;

        var result = FortressDimensionResolver.Resolve(
            4, 3, "24", config, "12");

        Assert.False(result.Allowed);
        Assert.True(result.BlockCount > 500);
        Assert.Contains(
            "construction limit",
            result.RejectionReason!);
    }

    [Theory]
    [InlineData(-10, 3)]
    [InlineData(0, 3)]
    [InlineData(12, 12)]
    [InlineData(32, 32)]
    [InlineData(100, 64)]
    public void MaximumHeightConfigurationIsValidated(
        int configuredHeight,
        int expectedHeight)
    {
        var config = CreateConfig();
        config.MaxFortressHeight = configuredHeight;

        config.Validate();

        Assert.Equal(
            expectedHeight,
            config.MaxFortressHeight);
    }

    [Fact]
    public void PlannerRespectsExplicitHeight()
    {
        var plan = FortressConstructionPlanner.Create(
            2f, 1f, "24", 100.0, CreateConfig(), "12");

        Assert.True(plan.Allowed);
        Assert.Equal(24, plan.Radius);
        Assert.Equal(12, plan.Height);

        Assert.Equal(
            FortressGeometry.CountBlocks(24, 12),
            plan.BlockCount);
    }

    [Fact]
    public void TallerFortressRequiresMoreMana()
    {
        var config = CreateConfig();

        var shorter = FortressConstructionPlanner.Create(
            2f, 1f, "12", 100.0, config, "3");

        var taller = FortressConstructionPlanner.Create(
            2f, 1f, "12", 100.0, config, "12");

        Assert.True(shorter.Allowed);
        Assert.True(taller.Allowed);

        Assert.True(
            taller.BlockCount > shorter.BlockCount);

        Assert.True(
            taller.RequiredManaCost >
            shorter.RequiredManaCost);
    }

    [Fact]
    public void CombinedDimensionsDetermineManaCost()
    {
        var config = CreateConfig();

        var plan = FortressConstructionPlanner.Create(
            2f, 1f, "24", 100.0, config, "12");

        Assert.True(plan.Allowed);

        double expectedMana =
            config.BaseConstructionMana +
            FortressGeometry.CountBlocks(24, 12) *
            config.ManaPerConstructionBlock;

        Assert.Equal(
            expectedMana,
            plan.RequiredManaCost,
            6);
    }

    [Fact]
    public void ExplicitHeightPreservesOriginalManaFloor()
    {
        var plan = FortressConstructionPlanner.Create(
            2f, 1f, "5", 1000.0, CreateConfig(), "3");

        Assert.True(plan.Allowed);
        Assert.Equal(1000.0, plan.RequiredManaCost);
        Assert.Equal(0.0, plan.AdditionalManaCost);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("33")]
    [InlineData("invalid")]
    public void RejectedHeightCannotProduceApprovedPlan(
        string requestedHeight)
    {
        var plan = FortressConstructionPlanner.Create(
            2f, 1f, "12", 100.0,
            CreateConfig(), requestedHeight);

        Assert.False(plan.Allowed);
        Assert.Equal(0.0, plan.RequiredManaCost);
        Assert.Equal(0.0, plan.AdditionalManaCost);
        Assert.NotNull(plan.RejectionReason);
    }

    [Fact]
    public void PlannerEnforcesCombinedConstructionBudget()
    {
        var config = CreateConfig();
        config.MaxConstructionBlocks = 500;

        var plan = FortressConstructionPlanner.Create(
            2f, 1f, "24", 100.0, config, "12");

        Assert.False(plan.Allowed);
        Assert.True(plan.BlockCount > 500);
        Assert.Equal(0.0, plan.RequiredManaCost);

        Assert.Contains(
            "construction limit",
            plan.RejectionReason!);
    }

}
