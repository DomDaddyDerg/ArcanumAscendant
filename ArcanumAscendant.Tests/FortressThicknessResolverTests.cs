
using ArcanumAscendant.Features.Construction;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressThicknessResolverTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    public void DefaultThicknessPreservesExistingGeometry(
        string? requestedThickness)
    {
        var result = FortressDimensionResolver.Resolve(
            10,
            12,
            "10",
            new ConstructionConfig(),
            "12",
            requestedThickness);

        Assert.True(result.Allowed);
        Assert.Equal(10, result.Radius);
        Assert.Equal(12, result.Height);
        Assert.Equal(1, result.Thickness);
        Assert.Equal(1073, result.BlockCount);
    }

    [Theory]
    [InlineData("2", 2)]
    [InlineData("3", 3)]
    [InlineData("4", 4)]
    [InlineData("5", 5)]
    public void ValidExplicitThicknessIsPreserved(
        string requestedThickness,
        int expected)
    {
        var result = FortressDimensionResolver.Resolve(
            10,
            12,
            "10",
            new ConstructionConfig(),
            "12",
            requestedThickness);

        Assert.True(result.Allowed);
        Assert.Equal(expected, result.Thickness);

        Assert.Equal(
            FortressGeometry.CountBlocks(10, 12, expected),
            result.BlockCount);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("two")]
    [InlineData("2.5")]
    [InlineData("-1")]
    [InlineData("+2")]
    [InlineData(" ")]
    [InlineData(" 2")]
    [InlineData("2 ")]
    [InlineData("2147483648")]
    public void InvalidThicknessIsRejected(
        string requestedThickness)
    {
        var result = FortressDimensionResolver.Resolve(
            10,
            12,
            "10",
            new ConstructionConfig(),
            "12",
            requestedThickness);

        Assert.False(result.Allowed);
        Assert.Contains(
            "invalid",
            result.RejectionReason!);
    }

    [Fact]
    public void ZeroThicknessIsRejected()
    {
        var result = FortressDimensionResolver.Resolve(
            10,
            12,
            "10",
            new ConstructionConfig(),
            "12",
            "0");

        Assert.False(result.Allowed);
        Assert.Contains(
            "minimum",
            result.RejectionReason!);
    }

    [Theory]
    [InlineData(1, "2")]
    [InlineData(3, "4")]
    [InlineData(5, "6")]
    [InlineData(16, "17")]
    public void ThicknessAboveServerMaximumIsRejected(
        int maximum,
        string requestedThickness)
    {
        var config = new ConstructionConfig
        {
            MaxFortressWallThickness = maximum
        };

        var result = FortressDimensionResolver.Resolve(
            24,
            3,
            "24",
            config,
            "3",
            requestedThickness);

        Assert.False(result.Allowed);
        Assert.Contains(
            "server limit",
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
            10,
            6,
            radius,
            new ConstructionConfig(),
            "6",
            thickness);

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
            10,
            6,
            radius,
            new ConstructionConfig(),
            "6",
            thickness);

        Assert.True(result.Allowed);
        Assert.Equal(expected, result.Thickness);
    }

    [Fact]
    public void AbsoluteMaximumIsEnforcedWithoutValidation()
    {
        var config = new ConstructionConfig
        {
            MaxFortressWallThickness = 100
        };

        var result = FortressDimensionResolver.Resolve(
            32,
            3,
            "32",
            config,
            "3",
            "17");

        Assert.False(result.Allowed);
        Assert.Contains(
            "server limit of 16",
            result.RejectionReason!);
    }

    [Fact]
    public void ThicknessWorksWithAutomaticRadiusAndHeight()
    {
        var config = new ConstructionConfig
        {
            FortressRadiusMultiplier = 2.0
        };

        var result = FortressDimensionResolver.Resolve(
            5,
            6,
            null,
            config,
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
    public void ThicknessOfOneRemainsAvailableAtMinimumLimit()
    {
        var config = new ConstructionConfig
        {
            MaxFortressWallThickness = 1
        };

        var result = FortressDimensionResolver.Resolve(
            10,
            12,
            "10",
            config,
            "12");

        Assert.True(result.Allowed);
        Assert.Equal(1, result.Thickness);
        Assert.Equal(1073, result.BlockCount);
    }
}
