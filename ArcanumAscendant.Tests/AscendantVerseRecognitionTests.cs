using System;
using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public class AscendantVerseRecognitionTests
{
    [Theory]
    [InlineData("earth_fortress")]
    [InlineData("fireball")]
    [InlineData("own:test")]
    public void NonAscendantSpellsRemainEligible(
        string spellId)
    {
        Assert.True(
            AscendantVerseRecognition.Allows(
                spellId,
                Array.Empty<string>()));
    }

    [Theory]
    [InlineData("primordial earth")]
    [InlineData("heed my call")]
    [InlineData("heed my call with")]
    [InlineData("with indomitable strength")]
    [InlineData("build a small castle upon me")]
    [InlineData("five paces outward")]
    [InlineData("eight paces high")]
    [InlineData("wall thickness of three")]
    [InlineData("sleeping")]
    [InlineData("awaken with the breath of")]
    public void UnrelatedSpeechCannotMatchIgnition(
        string speech)
    {
        Assert.False(
            AscendantVerseRecognition.Allows(
                "ascendant_ignite",
                speech.Split(' ')));
    }

    [Theory]
    [InlineData("sleeping embers")]
    [InlineData("sleeping EMBERS")]
    [InlineData("awaken with the breath of flame")]
    [InlineData("спящие угли")]
    [InlineData("пламени")]
    [InlineData("сплячі жарини")]
    [InlineData("полум'я")]
    [InlineData("полум’я")]
    public void DistinctiveAnchorsPermitIgnition(
        string speech)
    {
        Assert.True(
            AscendantVerseRecognition.Allows(
                "ascendant_ignite",
                speech.Split(' ')));
    }

    [Fact]
    public void CompleteFortressIncantationRejectsIgnition()
    {
        const string speech =
            "primordial earth ancient stone beneath my feet " +
            "heed my call with indomitable strength and the " +
            "weight of the mountain build a small castle " +
            "upon me five paces outward eight paces high " +
            "wall thickness of three let it rise with " +
            "unshakable power so be it";

        Assert.False(
            AscendantVerseRecognition.Allows(
                "ascendant_ignite",
                speech.Split(' ')));
    }

    [Fact]
    public void EveryFortressSpeechPrefixRejectsIgnition()
    {
        string[] speech =
            ("primordial earth ancient stone beneath my feet " +
             "heed my call with indomitable strength and the " +
             "weight of the mountain build a small castle " +
             "upon me five paces outward eight paces high " +
             "wall thickness of three let it rise with " +
             "unshakable power so be it")
            .Split(' ');

        for (int length = 0; length <= speech.Length; length++)
        {
            Assert.False(
                AscendantVerseRecognition.Allows(
                    "ascendant_ignite",
                    speech[..length]));
        }
    }

    [Fact]
    public void UnknownAscendantSpellRejectsVerseMatching()
    {
        Assert.False(
            AscendantVerseRecognition.Allows(
                "ascendant_future_spell",
                new[] { "embers", "flame" }));
    }
}