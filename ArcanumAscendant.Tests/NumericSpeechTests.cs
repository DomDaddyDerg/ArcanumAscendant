using System.Collections.Generic;
using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public class NumericSpeechTests
{
    [Fact]
    public void TokenizationNormalizesCaseAndPunctuation()
    {
        string[] tokens = NumericSpeech.Tokenize(
            new[] { "Twenty-four, PACES!" });

        Assert.Equal(
            new[] { "twenty", "four", "paces" },
            tokens);
    }

    [Theory]
    [InlineData("zero")]
    [InlineData("one")]
    [InlineData("twenty")]
    [InlineData("hundred")]
    [InlineData("123")]
    public void NumericTokensAreRecognized(string token)
    {
        Assert.True(
            NumericSpeech.IsNumberToken(token));
    }

    [Theory]
    [InlineData("earth")]
    [InlineData("flame")]
    [InlineData("water")]
    public void UnrelatedTokensAreNotNumeric(string token)
    {
        Assert.False(
            NumericSpeech.IsNumberToken(token));
    }

    [Fact]
    public void ExactTokenSequenceMatches()
    {
        Assert.True(
            NumericSpeech.Matches(
                new[] { "raise", "five", "paces" },
                1,
                new[] { "five", "paces" }));
    }

    [Fact]
    public void OutOfBoundsSequenceDoesNotMatch()
    {
        Assert.False(
            NumericSpeech.Matches(
                new[] { "five" },
                0,
                new[] { "five", "paces" }));
    }

    [Fact]
    public void NegativeStartDoesNotMatch()
    {
        Assert.False(
            NumericSpeech.Matches(
                new[] { "five" },
                -1,
                new[] { "five" }));
    }

    [Fact]
    public void LargerNumberSuffixDoesNotMatch()
    {
        Assert.False(
            NumericSpeech.MatchesCompletePhrase(
                new[] { "twenty", "four", "paces" },
                1,
                new[] { "four", "paces" }));
    }

    [Fact]
    public void LargerNumberPrefixDoesNotMatch()
    {
        Assert.False(
            NumericSpeech.MatchesCompletePhrase(
                new[] { "radius", "twenty", "four" },
                0,
                new[] { "radius", "twenty" }));
    }

    [Fact]
    public void CompleteNumericPhraseMatches()
    {
        Assert.True(
            NumericSpeech.MatchesCompletePhrase(
                new[] { "twenty", "four", "paces" },
                0,
                new[] { "twenty", "four", "paces" }));
    }

    [Fact]
    public void CustomMeasurementUnitsAreSupported()
    {
        var units = new Dictionary<string, string>
        {
            ["liter"] = "liters",
            ["liters"] = "liters"
        };

        var measurements =
            NumericSpeech.ExtractMeasurements(
                new[] { "conjure five liters of water" },
                units);

        Assert.Equal(
            new[] { "five liters" },
            measurements);
    }

    [Fact]
    public void SingularUnitsCanBeCanonicalized()
    {
        var units = new Dictionary<string, string>
        {
            ["liter"] = "liters"
        };

        var measurements =
            NumericSpeech.ExtractMeasurements(
                new[] { "one liter" },
                units);

        Assert.Equal(
            new[] { "one liters" },
            measurements);
    }

    [Fact]
    public void UnregisteredMeasurementUnitsAreIgnored()
    {
        var units = new Dictionary<string, string>
        {
            ["liters"] = "liters"
        };

        var measurements =
            NumericSpeech.ExtractMeasurements(
                new[] { "five paces" },
                units);

        Assert.Empty(measurements);
    }

    [Fact]
    public void MultipleMeasurementsPreserveTheirOrder()
    {
        var units = new Dictionary<string, string>
        {
            ["liters"] = "liters"
        };

        var measurements =
            NumericSpeech.ExtractMeasurements(
                new[]
                {
                    "five liters and twenty-four liters"
                },
                units);

        Assert.Equal(
            new[] { "five liters", "twenty four liters" },
            measurements);
    }
}