using ArcanumAscendant.Features.Spellcraft;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class SpeechParsingTests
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

    [Fact]
    public void ContainsExpectedTotalEntries()
    {
        Assert.Equal(
            1355,
            SpellVocabulary.GetEntries().Count());
    }

    [Theory]
    [InlineData(SpellVocabulary.RadiusDial, 558)]
    [InlineData(SpellVocabulary.HeightDial, 682)]
    [InlineData(SpellVocabulary.ThicknessDial, 115)]
    public void ContainsExpectedDialEntries(
        string dial,
        int expected)
    {
        var entries = SpellVocabulary.GetEntries()
            .Where(entry =>
                entry.Key.StartsWith(dial + ":"));

        Assert.Equal(expected, entries.Count());
    }

    [Fact]
    public void VocabularyContainsNoDuplicatePhrases()
    {
        var entries = SpellVocabulary.GetEntries()
            .ToArray();

        Assert.Equal(
            entries.Length,
            entries.Select(entry => entry.Phrase)
                .Distinct()
                .Count());
    }

    [Fact]
    public void AllThicknessValuesAreRegistered()
    {
        var entries = SpellVocabulary.GetEntries()
            .Where(entry =>
                entry.Key.StartsWith(
                    SpellVocabulary.ThicknessDial + ":"))
            .ToArray();

        for (int thickness = 1;
             thickness <= 16;
             thickness++)
        {
            Assert.Contains(
                entries,
                entry => entry.Key ==
                    $"{SpellVocabulary.ThicknessDial}:{thickness}");
        }
    }

    [Theory]
    [InlineData("one pace thick", 1)]
    [InlineData("one step thick", 1)]
    [InlineData("one block thick", 1)]
    [InlineData("three paces thick", 3)]
    [InlineData("four steps thick", 4)]
    [InlineData("five blocks thick", 5)]
    [InlineData("thickness two", 2)]
    [InlineData("thickness of three", 3)]
    [InlineData("wall thickness four", 4)]
    [InlineData("wall thickness of five", 5)]
    [InlineData("sixteen paces thick", 16)]
    public void ThicknessPhraseMapsToExpectedDial(
        string phrase,
        int thickness)
    {
        var entry = Assert.Single(
            SpellVocabulary.GetEntries(),
            entry => entry.Phrase == phrase);

        Assert.Equal("dial", entry.Role);

        Assert.Equal(
            $"{SpellVocabulary.ThicknessDial}:{thickness}",
            entry.Key);
    }

    [Theory]
    [InlineData("zero paces thick")]
    [InlineData("seventeen paces thick")]
    [InlineData("twenty paces thick")]
    public void UnsupportedThicknessIsNotRegistered(
        string phrase)
    {
        Assert.DoesNotContain(
            SpellVocabulary.GetEntries(),
            entry => entry.Phrase == phrase);
    }
}
