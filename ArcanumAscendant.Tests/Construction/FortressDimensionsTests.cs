
using System;
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressDimensionsTests
{
    private static ConstructionConfig CreateConfig(
        int maxRadius = 32,
        double multiplier = 3.0)
    {
        return new ConstructionConfig
        {
            Enabled = true,
            MaxFortressRadius = maxRadius,
            MaxFortressHeight = 32,
            FortressRadiusMultiplier = multiplier,
            MaxConstructionBlocks = 6000
        };
    }

    [Theory]
    [InlineData(1f, 1f, 4, 4)]
    [InlineData(5f, 1f, 8, 6)]
    [InlineData(10f, 1f, 12, 8)]
    [InlineData(11f, 1f, 13, 8)]
    [InlineData(12f, 1f, 13, 8)]
    [InlineData(11f, 2.1f, 27, 18)]
    [InlineData(5f, 0.5f, 4, 3)]
    public void CalculatesOriginalDimensions(
        float level,
        float size,
        int expectedRadius,
        int expectedHeight)
    {
        var result = FortressBaseDimensions.Calculate(
            level, size);

        Assert.Equal(expectedRadius, result.Radius);
        Assert.Equal(expectedHeight, result.Height);
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(-1f, 1f)]
    [InlineData(float.NaN, 1f)]
    [InlineData(float.PositiveInfinity, 1f)]
    [InlineData(1f, 0f)]
    [InlineData(1f, -1f)]
    [InlineData(1f, float.NaN)]
    [InlineData(1f, float.PositiveInfinity)]
    public void RejectsInvalidBaseDimensions(
        float level,
        float size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FortressBaseDimensions.Calculate(
                level, size));
    }

    [Theory]
    [InlineData(5, 6, null, null, null, 24, 15, 6, 1)]
    [InlineData(5, 6, "5", null, null, 24, 5, 6, 1)]
    [InlineData(5, 6, "12", null, null, 24, 12, 6, 1)]
    [InlineData(5, 6, "24", null, null, 24, 24, 6, 1)]
    [InlineData(4, 3, "5", "3", null, 32, 5, 3, 1)]
    [InlineData(4, 3, "5", "12", null, 32, 5, 12, 1)]
    [InlineData(4, 3, "5", "24", null, 32, 5, 24, 1)]
    [InlineData(4, 3, "5", "32", null, 32, 5, 32, 1)]
    [InlineData(4, 1, "5", null, null, 32, 5, 1, 1)]
    [InlineData(4, 3, "5", null, null, 32, 5, 3, 1)]
    [InlineData(4, 8, "5", null, null, 32, 5, 8, 1)]
    [InlineData(4, 18, "5", null, null, 32, 5, 18, 1)]
    [InlineData(4, 3, null, "12", null, 32, 12, 12, 1)]
    [InlineData(4, 3, "24", "12", null, 32, 24, 12, 1)]
    [InlineData(10, 12, "10", "12", "2", 32, 10, 12, 2)]
    [InlineData(10, 12, "10", "12", "3", 32, 10, 12, 3)]
    [InlineData(10, 12, "10", "12", "4", 32, 10, 12, 4)]
    [InlineData(10, 12, "10", "12", "5", 32, 10, 12, 5)]
    public void ResolvesValidDimensions(
        int originalRadius,
        int originalHeight,
        string? requestedRadius,
        string? requestedHeight,
        string? requestedThickness,
        int maxRadius,
        int expectedRadius,
        int expectedHeight,
        int expectedThickness)
    {
        var result = FortressDimensionResolver.Resolve(
            originalRadius,
            originalHeight,
            requestedRadius,
            CreateConfig(maxRadius),
            requestedHeight,
            requestedThickness);

        Assert.True(result.Allowed);
        Assert.Equal(expectedRadius, result.Radius);
        Assert.Equal(expectedHeight, result.Height);
        Assert.Equal(expectedThickness, result.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(
                expectedRadius,
                expectedHeight,
                expectedThickness),
            result.BlockCount);
    }

    [Theory]
    // Invalid radius
    [InlineData("0", null, null, "minimum")]
    [InlineData("2", null, null, "minimum")]
    [InlineData("25", null, null, "server limit")]
    [InlineData("32", null, null, "server limit")]
    [InlineData("64", null, null, "server limit")]
    [InlineData("-5", null, null, "invalid")]
    [InlineData("invalid", null, null, "invalid")]
    [InlineData("12.5", null, null, "invalid")]

    // Invalid height
    [InlineData("5", "0", null, "minimum")]
    [InlineData("5", "1", null, "minimum")]
    [InlineData("5", "2", null, "minimum")]
    [InlineData("5", "-5", null, "invalid")]
    [InlineData("5", "33", null, "server limit")]
    [InlineData("5", "65", null, "server limit")]
    [InlineData("5", "twelve", null, "invalid")]
    [InlineData("5", "12.5", null, "invalid")]
    [InlineData("5", "999999999999", null, "invalid")]

    // Invalid thickness
    [InlineData("10", "12", "abc", "invalid")]
    [InlineData("10", "12", "two", "invalid")]
    [InlineData("10", "12", "2.5", "invalid")]
    [InlineData("10", "12", "-1", "invalid")]
    [InlineData("10", "12", "+2", "invalid")]
    [InlineData("10", "12", " ", "invalid")]
    [InlineData("10", "12", " 2", "invalid")]
    [InlineData("10", "12", "2 ", "invalid")]
    [InlineData("10", "12", "2147483648", "invalid")]
    [InlineData("10", "12", "0", "minimum")]
    public void RejectsInvalidExplicitDimensions(
        string? radius,
        string? height,
        string? thickness,
        string expectedReason)
    {
        var result = FortressDimensionResolver.Resolve(
            5,
            6,
            radius,
            CreateConfig(maxRadius: 24),
            height,
            thickness);

        Assert.False(result.Allowed);

        Assert.Contains(
            expectedReason,
            result.RejectionReason!);
    }

    [Theory]
    [InlineData(5, 0, "12")]
    [InlineData(5, -1, "12")]
    [InlineData(5, 65, "12")]
    [InlineData(4, 0, "5")]
    [InlineData(4, -1, "5")]
    [InlineData(4, 65, "5")]
    public void RejectsInvalidAutomaticHeight(
        int originalRadius,
        int originalHeight,
        string radius)
    {
        var result = FortressDimensionResolver.Resolve(
            originalRadius,
            originalHeight,
            radius,
            CreateConfig());

        Assert.False(result.Allowed);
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
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    public void DefaultThicknessPreservesVerifiedGeometry(
        string? requestedThickness)
    {
        var result = FortressDimensionResolver.Resolve(
            10, 12, "10",
            new ConstructionConfig(),
            "12", requestedThickness);

        Assert.True(result.Allowed);
        Assert.Equal(10, result.Radius);
        Assert.Equal(12, result.Height);
        Assert.Equal(1, result.Thickness);
        Assert.Equal(1073, result.BlockCount);
    }

    [Theory]
    [InlineData(1, "2", 24)]
    [InlineData(3, "4", 24)]
    [InlineData(5, "6", 24)]
    [InlineData(16, "17", 24)]
    [InlineData(100, "17", 32)]
    public void ThicknessRespectsServerAndAbsoluteLimits(
        int maximum,
        string requestedThickness,
        int radius)
    {
        var config = new ConstructionConfig
        {
            MaxFortressWallThickness = maximum
        };

        var result = FortressDimensionResolver.Resolve(
            radius,
            3,
            radius.ToString(),
            config,
            "3",
            requestedThickness);

        Assert.False(result.Allowed);

        Assert.Contains(
            $"server limit of {Math.Min(maximum, 16)}",
            result.RejectionReason!);
    }

    [Theory]
    [InlineData("3", "3")]
    [InlineData("3", "4")]
    [InlineData("4", "4")]
    [InlineData("5", "5")]
    public void ThicknessCannotConsumeEntireRadius(
        string radius,
        string thickness)
    {
        var result = FortressDimensionResolver.Resolve(
            10, 6, radius,
            new ConstructionConfig(),
            "6", thickness);

        Assert.False(result.Allowed);

        Assert.Contains(
            "cannot have walls thicker",
            result.RejectionReason!);
    }

    [Theory]
    [InlineData("3", "2", 2)]
    [InlineData("4", "3", 3)]
    [InlineData("5", "4", 4)]
    [InlineData("6", "5", 5)]
    public void RadiusMinusOneThicknessIsAccepted(
        string radius,
        string thickness,
        int expected)
    {
        var result = FortressDimensionResolver.Resolve(
            10, 6, radius,
            new ConstructionConfig(),
            "6", thickness);

        Assert.True(result.Allowed);
        Assert.Equal(expected, result.Thickness);
    }

    [Fact]
    public void ThicknessWorksWithAutomaticRadiusAndHeight()
    {
        var config = CreateConfig(multiplier: 2.0);

        var result = FortressDimensionResolver.Resolve(
            5, 6, null, config,
            requestedThickness: "3");

        Assert.True(result.Allowed);
        Assert.Equal(10, result.Radius);
        Assert.Equal(6, result.Height);
        Assert.Equal(3, result.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(10, 6, 3),
            result.BlockCount);
    }

    [Fact]
    public void MinimumThicknessRemainsAvailable()
    {
        var config = new ConstructionConfig
        {
            MaxFortressWallThickness = 1
        };

        var result = FortressDimensionResolver.Resolve(
            10, 12, "10", config, "12");

        Assert.True(result.Allowed);
        Assert.Equal(1, result.Thickness);
        Assert.Equal(1073, result.BlockCount);
    }

    [Theory]
    [InlineData(100, 5, 6, "24", null)]
    [InlineData(500, 4, 3, "24", "12")]
    public void ConstructionOverBudgetIsRejected(
        int budget,
        int originalRadius,
        int originalHeight,
        string radius,
        string? height)
    {
        var config = CreateConfig();
        config.MaxConstructionBlocks = budget;

        var result = FortressDimensionResolver.Resolve(
            originalRadius,
            originalHeight,
            radius,
            config,
            height);

        Assert.False(result.Allowed);
        Assert.True(result.BlockCount > budget);

        Assert.Contains(
            "construction limit",
            result.RejectionReason!);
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
    public void ThickWallsCanCauseBudgetRejection()
    {
        int thinCount = FortressGeometry.CountBlocks(
            10, 12, 1);

        int thickCount = FortressGeometry.CountBlocks(
            10, 12, 3);

        var config = new ConstructionConfig
        {
            MaxConstructionBlocks = thinCount
        };

        var thin = FortressDimensionResolver.Resolve(
            10, 12, "10", config, "12", "1");

        var thick = FortressDimensionResolver.Resolve(
            10, 12, "10", config, "12", "3");

        Assert.True(thin.Allowed);
        Assert.False(thick.Allowed);
        Assert.Equal(10, thick.Radius);
        Assert.Equal(12, thick.Height);
        Assert.Equal(3, thick.Thickness);
        Assert.Equal(thickCount, thick.BlockCount);

        Assert.Contains(
            "construction limit",
            thick.RejectionReason!);
    }

    [Fact]
    public void DefaultWallThicknessRemainsOne()
    {
        var dimensions = new FortressDimensions(
            true, 10, 12, 1073);

        Assert.Equal(1, dimensions.Thickness);
    }

    [Fact]
    public void DimensionsPreserveExplicitThickness()
    {
        var dimensions = new FortressDimensions(
            true, 10, 12, 2000,
            Thickness: 3);

        Assert.Equal(3, dimensions.Thickness);
    }

    [Fact]
    public void ExistingRejectionConstructorRemainsCompatible()
    {
        var dimensions = new FortressDimensions(
            false, 0, 0, 0,
            "Construction refused.");

        Assert.False(dimensions.Allowed);

        Assert.Equal(
            "Construction refused.",
            dimensions.RejectionReason);

        Assert.Equal(1, dimensions.Thickness);
    }
}
