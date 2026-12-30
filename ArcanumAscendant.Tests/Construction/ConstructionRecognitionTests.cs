using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class ConstructionRecognitionTests
{
    [Theory]
    [InlineData("five paces outward", "5")]
    [InlineData("twenty four paces outward", "24")]
    [InlineData("twenty-four paces outward", "24")]
    [InlineData("24 paces outward", "24")]
    [InlineData("radius of thirty two", "32")]
    [InlineData("sixty four paces around me", "64")]
    public void Extract_RecognizesRadius(
        string speech,
        string expected)
    {
        var result = ConstructionParameterRecognition.Extract(
            new[] { speech });

        Assert.Single(result);
        Assert.Equal(
            expected,
            result[SpellVocabulary.RadiusDial]);
    }

    [Theory]
    [InlineData("twelve paces high", "12")]
    [InlineData("eight paces toward the heavens", "8")]
    [InlineData("twelve paces towards the heavens", "12")]
    [InlineData("twenty-four paces upward", "24")]
    [InlineData("32 paces high", "32")]
    [InlineData("height of sixty four", "64")]
    public void Extract_RecognizesHeight(
        string speech,
        string expected)
    {
        var result = ConstructionParameterRecognition.Extract(
            new[] { speech });

        Assert.Single(result);
        Assert.Equal(
            expected,
            result[SpellVocabulary.HeightDial]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ascendant Citadel. So be it!")]
    [InlineData("Build a small castle upon me.")]
    [InlineData("Let it rise with unshakable power.")]
    public void Extract_NoExplicitParameters(
        string speech)
    {
        var result = ConstructionParameterRecognition.Extract(
            new[] { speech });

        Assert.Empty(result);
    }

    [Fact]
    public void Extract_RecognizesCombinedDimensions()
    {
        var result = ConstructionParameterRecognition.Extract(
            new[]
            {
                "Build a small castle upon me,",
                "ten paces outward and",
                "twelve paces toward the heavens."
            });

        Assert.Equal(2, result.Count);

        Assert.Equal(
            "10",
            result[SpellVocabulary.RadiusDial]);

        Assert.Equal(
            "12",
            result[SpellVocabulary.HeightDial]);
    }

    [Fact]
    public void Extract_LastRadiusWins()
    {
        var result = ConstructionParameterRecognition.Extract(
            new[]
            {
                "five paces outward",
                "ten paces outward"
            });

        Assert.Single(result);

        Assert.Equal(
            "10",
            result[SpellVocabulary.RadiusDial]);
    }

    [Fact]
    public void Extract_LastHeightWins()
    {
        var result = ConstructionParameterRecognition.Extract(
            new[]
            {
                "eight paces high",
                "twelve paces high"
            });

        Assert.Single(result);

        Assert.Equal(
            "12",
            result[SpellVocabulary.HeightDial]);
    }

    [Theory]
    [InlineData(
        "ten paces outward",
        "10 paces outward",
        true)]
    [InlineData(
        "twelve paces high",
        "height twelve",
        true)]
    [InlineData(
        "ten paces outward",
        "five paces outward",
        false)]
    [InlineData(
        "twelve paces high",
        "eight paces high",
        false)]
    [InlineData(
        "ten paces outward",
        "build a castle",
        false)]
    [InlineData(
        "build a castle",
        "ten paces outward",
        false)]
    [InlineData(
        "ten paces outward",
        "ten paces high",
        false)]
    [InlineData(
        "ten paces outward and twelve paces high",
        "twelve paces high and ten paces outward",
        true)]
    [InlineData(
        "build a castle",
        "raise a fortress",
        true)]
    public void Equivalent_ComparesParameters(
        string first,
        string second,
        bool expected)
    {
        var firstParameters =
            ConstructionParameterRecognition.Extract(
                new[] { first });

        var secondParameters =
            ConstructionParameterRecognition.Extract(
                new[] { second });

        Assert.Equal(
            expected,
            ConstructionParameterRecognition.Equivalent(
                firstParameters,
                secondParameters));
    }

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
