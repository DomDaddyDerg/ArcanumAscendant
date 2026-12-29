
using System.Linq;
using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class SpellVocabularyTests
{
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
