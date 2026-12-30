using System;
using ArcanumAscendant.Features.SpellFramework.Registration;
using Xunit;

namespace ArcanumAscendant.Tests;

public class SpellRecognitionRulesTests
{
    [Fact]
    public void NullAnchorsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => new SpellRecognitionRules(null!));
    }

    [Fact]
    public void EmptyAnchorCollectionIsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => new SpellRecognitionRules(
                Array.Empty<string>()));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData("multiple words")]
    [InlineData("multiple\twords")]
    public void InvalidAnchorsAreRejected(string anchor)
    {
        Assert.Throws<ArgumentException>(
            () => new SpellRecognitionRules(
                new[] { anchor }));
    }

    [Fact]
    public void NullSpeechIsRejected()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.Throws<ArgumentNullException>(
            () => rules.Allows(null!));
    }

    [Fact]
    public void EmptySpeechIsRejected()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.False(
            rules.Allows(Array.Empty<string>()));
    }

    [Theory]
    [InlineData("ember")]
    [InlineData("EMBER")]
    [InlineData("Ember")]
    public void AnchorMatchingIgnoresCase(string word)
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.True(
            rules.Allows(new[] { word }));
    }

    [Theory]
    [InlineData("embers")]
    [InlineData("remember")]
    [InlineData("emberlight")]
    [InlineData("ember,")]
    public void PartialWordsDoNotMatch(string word)
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.False(
            rules.Allows(new[] { word }));
    }

    [Fact]
    public void AnyRegisteredAnchorPermitsRecognition()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember", "flame" });

        Assert.True(
            rules.Allows(
                new[] { "awaken", "flame" }));
    }

    [Fact]
    public void UnrelatedWordsDoNotPermitRecognition()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember", "flame" });

        Assert.False(
            rules.Allows(
                new[] { "ancient", "earth", "rise" }));
    }

    [Fact]
    public void DuplicateAnchorsAreHarmless()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember", "EMBER", "ember" });

        Assert.True(
            rules.Allows(new[] { "ember" }));
    }

    [Fact]
    public void SourceCollectionChangesDoNotAlterRules()
    {
        string[] anchors = { "ember" };

        var rules =
            new SpellRecognitionRules(anchors);

        anchors[0] = "water";

        Assert.True(
            rules.Allows(new[] { "ember" }));

        Assert.False(
            rules.Allows(new[] { "water" }));
    }

    [Fact]
    public void DifferentRulesRemainIndependent()
    {
        var fireRules = new SpellRecognitionRules(
            new[] { "ember" });

        var waterRules = new SpellRecognitionRules(
            new[] { "torrent" });

        Assert.True(
            fireRules.Allows(new[] { "ember" }));

        Assert.False(
            waterRules.Allows(new[] { "ember" }));

        Assert.True(
            waterRules.Allows(new[] { "torrent" }));

        Assert.False(
            fireRules.Allows(new[] { "torrent" }));
    }
}