using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public class ConstructionParameterRecognitionTests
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
}