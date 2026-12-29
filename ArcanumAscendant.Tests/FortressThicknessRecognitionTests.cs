
using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class FortressThicknessRecognitionTests
{
    [Theory]
    [InlineData("one pace thick", "1")]
    [InlineData("one step thick", "1")]
    [InlineData("one block thick", "1")]
    [InlineData("three paces thick", "3")]
    [InlineData("four steps thick", "4")]
    [InlineData("five blocks thick", "5")]
    [InlineData("thickness three", "3")]
    [InlineData("thickness of four", "4")]
    [InlineData("wall thickness five", "5")]
    [InlineData("wall thickness of sixteen", "16")]
    [InlineData("3 paces thick", "3")]
    [InlineData("THREE PACES THICK", "3")]
    public void RecognizesThickness(
        string speech,
        string expected)
    {
        var parameters =
            ConstructionParameterRecognition.Extract(
                speech.Split(' '));

        Assert.Single(parameters);

        Assert.Equal(
            expected,
            parameters[SpellVocabulary.ThicknessDial]);
    }

    [Fact]
    public void RecognizesAllThreeConstructionParameters()
    {
        const string speech =
            "build a small castle upon me " +
            "ten paces outward " +
            "twelve paces toward the heavens " +
            "with walls three paces thick";

        var parameters =
            ConstructionParameterRecognition.Extract(
                speech.Split(' '));

        Assert.Equal(3, parameters.Count);

        Assert.Equal(
            "10",
            parameters[SpellVocabulary.RadiusDial]);

        Assert.Equal(
            "12",
            parameters[SpellVocabulary.HeightDial]);

        Assert.Equal(
            "3",
            parameters[SpellVocabulary.ThicknessDial]);
    }

    [Fact]
    public void UnspecifiedThicknessRemainsAbsent()
    {
        var parameters =
            ConstructionParameterRecognition.Extract(
                "ten paces outward twelve paces high"
                    .Split(' '));

        Assert.Equal(2, parameters.Count);

        Assert.False(
            parameters.ContainsKey(
                SpellVocabulary.ThicknessDial));
    }

    [Fact]
    public void LastThicknessValueWins()
    {
        var parameters =
            ConstructionParameterRecognition.Extract(
                "three paces thick five paces thick"
                    .Split(' '));

        Assert.Single(parameters);

        Assert.Equal(
            "5",
            parameters[SpellVocabulary.ThicknessDial]);
    }

    [Theory]
    [InlineData(
        "three paces thick",
        "five paces thick",
        false)]
    [InlineData(
        "three paces thick",
        "",
        false)]
    [InlineData(
        "",
        "three paces thick",
        false)]
    [InlineData(
        "one pace thick",
        "",
        false)]
    [InlineData(
        "three paces thick",
        "thickness of three",
        true)]
    [InlineData(
        "three paces thick",
        "3 blocks thick",
        true)]
    [InlineData(
        "one pace thick",
        "one block thick",
        true)]
    [InlineData(
        "three paces thick",
        "three paces thick",
        true)]
    [InlineData(
        "ten paces outward twelve paces high three paces thick",
        "ten paces outward twelve paces high five paces thick",
        false)]
    [InlineData(
        "ten paces outward twelve paces high three paces thick",
        "ten paces outward twelve paces high",
        false)]
    [InlineData(
        "ten paces outward twelve paces high",
        "ten paces outward twelve paces high three paces thick",
        false)]
    [InlineData(
        "ten paces outward twelve paces high three paces thick",
        "three paces thick twelve paces high ten paces outward",
        true)]
    [InlineData(
        "ten paces outward twelve paces high three paces thick",
        "five paces outward twelve paces high three paces thick",
        false)]
    [InlineData(
        "ten paces outward twelve paces high three paces thick",
        "ten paces outward eight paces high three paces thick",
        false)]
    public void ProtectsConstructionParameterEquivalence(
        string original,
        string corrected,
        bool expected)
    {
        var first =
            ConstructionParameterRecognition.Extract(
                original.Split(' '));

        var second =
            ConstructionParameterRecognition.Extract(
                corrected.Split(' '));

        Assert.Equal(
            expected,
            ConstructionParameterRecognition.Equivalent(
                first,
                second));
    }
}
