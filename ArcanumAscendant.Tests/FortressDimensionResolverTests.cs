using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressDimensionResolverTests
{
    private static ConstructionConfig CreateConfig()
    {
        return new ConstructionConfig
        {
            Enabled = true,
            MaxFortressRadius = 24,
            FortressRadiusMultiplier = 3.0,
            MaxConstructionBlocks = 6000
        };
    }

    [Fact]
    public void UnspecifiedRadiusUsesAutomaticScaling()
    {
        var result = FortressDimensionResolver.Resolve(
            5, 6, null, CreateConfig());

        Assert.True(result.Allowed);
        Assert.Equal(15, result.Radius);
    }

    [Theory]
    [InlineData("5", 5)]
    [InlineData("12", 12)]
    [InlineData("24", 24)]
    public void ExplicitRadiusOverridesAutomaticScaling(
        string requestedRadius,
        int expectedRadius)
    {
        var result = FortressDimensionResolver.Resolve(
            5, 6, requestedRadius, CreateConfig());

        Assert.True(result.Allowed);
        Assert.Equal(expectedRadius, result.Radius);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("2")]
    [InlineData("25")]
    [InlineData("32")]
    [InlineData("64")]
    [InlineData("-5")]
    [InlineData("invalid")]
    [InlineData("12.5")]
    public void InvalidRadiusIsRejected(string requestedRadius)
    {
        var result = FortressDimensionResolver.Resolve(
            5, 6, requestedRadius, CreateConfig());

        Assert.False(result.Allowed);
        Assert.NotNull(result.RejectionReason);
    }

    [Fact]
    public void ConstructionOverBudgetIsRejected()
    {
        var config = CreateConfig();
        config.MaxConstructionBlocks = 100;

        var result = FortressDimensionResolver.Resolve(
            5, 6, "24", config);

        Assert.False(result.Allowed);
        Assert.True(result.BlockCount > 100);
        Assert.NotNull(result.RejectionReason);
    }

    [Fact]
    public void ConstructionAtExactBudgetIsAllowed()
    {
        var config = CreateConfig();

        config.MaxConstructionBlocks =
            FortressGeometry.CountBlocks(12, 6);

        var result = FortressDimensionResolver.Resolve(
            5, 6, "12", config);

        Assert.True(result.Allowed);
        Assert.Equal(
            config.MaxConstructionBlocks,
            result.BlockCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65)]
    public void InvalidHeightIsRejected(int height)
    {
        var result = FortressDimensionResolver.Resolve(
            5, height, "12", CreateConfig());

        Assert.False(result.Allowed);
    }
}