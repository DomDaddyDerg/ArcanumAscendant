using ArcanumAscendant.Features.SpellFramework.Parameters;
using Xunit;

namespace ArcanumAscendant.Tests;

public class IntegerSpellParameterTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingValuesRemainUnspecified(string? input)
    {
        var result = IntegerSpellParameter.Resolve(
            input, 3, 64);

        Assert.False(result.IsSpecified);
        Assert.False(result.IsValid);

        Assert.Equal(
            IntegerParameterStatus.Unspecified,
            result.Status);
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("three")]
    [InlineData("3.5")]
    [InlineData("3.0")]
    [InlineData("-3")]
    [InlineData("+3")]
    [InlineData(" 3")]
    [InlineData("3 ")]
    [InlineData("2147483648")]
    [InlineData("1,000")]
    public void InvalidIntegerFormatsAreRejected(string input)
    {
        var result = IntegerSpellParameter.Resolve(
            input, 3, 64);

        Assert.True(result.IsSpecified);
        Assert.False(result.IsValid);

        Assert.Equal(
            IntegerParameterStatus.Invalid,
            result.Status);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    public void ValuesBelowMinimumAreRejected(
        string input,
        int expected)
    {
        var result = IntegerSpellParameter.Resolve(
            input, 3, 64);

        Assert.Equal(
            IntegerParameterStatus.BelowMinimum,
            result.Status);

        Assert.Equal(expected, result.Value);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("65", 65)]
    [InlineData("100", 100)]
    [InlineData("2147483647", int.MaxValue)]
    public void ValuesAboveMaximumAreRejected(
        string input,
        int expected)
    {
        var result = IntegerSpellParameter.Resolve(
            input, 3, 64);

        Assert.Equal(
            IntegerParameterStatus.AboveMaximum,
            result.Status);

        Assert.Equal(expected, result.Value);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("3", 3)]
    [InlineData("24", 24)]
    [InlineData("64", 64)]
    [InlineData("003", 3)]
    public void ValidIntegersAreAccepted(
        string input,
        int expected)
    {
        var result = IntegerSpellParameter.Resolve(
            input, 3, 64);

        Assert.True(result.IsSpecified);
        Assert.True(result.IsValid);

        Assert.Equal(
            IntegerParameterStatus.Valid,
            result.Status);

        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void DifferentSpellsCanUseDifferentLimits()
    {
        var first = IntegerSpellParameter.Resolve(
            "10", 1, 16);

        var second = IntegerSpellParameter.Resolve(
            "10", 1, 8);

        Assert.True(first.IsValid);

        Assert.Equal(
            IntegerParameterStatus.AboveMaximum,
            second.Status);
    }

    [Fact]
    public void EqualMinimumAndMaximumAreSupported()
    {
        var result = IntegerSpellParameter.Resolve(
            "5", 5, 5);

        Assert.True(result.IsValid);
        Assert.Equal(5, result.Value);
    }
}