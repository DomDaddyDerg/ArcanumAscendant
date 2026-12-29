using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public class ConstructionCorrectionIntegrityTests
{
    [Theory]
    [InlineData("eight paces", "ten paces")]
    [InlineData("eight paces", "paces")]
    [InlineData("paces", "ten paces")]
    [InlineData("three blocks", "five blocks")]
    [InlineData("six steps", "seven steps")]
    [InlineData("twenty four paces", "twenty five paces")]
    [InlineData("eight paces outward", "ten paces outward")]
    [InlineData("six paces high", "eight paces high")]
    [InlineData("two paces thick", "three paces thick")]
    [InlineData("ninety nine paces", "nine paces")]
    [InlineData("eight paces", "eight blocks")]
    [InlineData("eight paces six steps", "six steps eight paces")]
    [InlineData("eight paces eight paces", "eight paces")]
    public void RejectsChangedMeasurements(
        string original,
        string corrected)
    {
        Assert.False(
            ConstructionParameterRecognition.CorrectionEquivalent(
                new[] { original },
                new[] { corrected }));
    }

    [Theory]
    [InlineData("eight paces", "8 paces")]
    [InlineData("twenty-four paces", "twenty four paces")]
    [InlineData("one pace", "one paces")]
    [InlineData("one block", "one blocks")]
    [InlineData("one step", "one steps")]
    [InlineData("ancient stones", "ancient stone")]
    [InlineData("eight paces", "Eight paces.")]
    [InlineData("eight paces outward", "8 paces outward")]
    [InlineData("six paces high", "6 paces high")]
    [InlineData("two paces thick", "2 paces thick")]
    [InlineData("eight paces six steps", "8 paces 6 steps")]
    [InlineData("", "")]
    public void AllowsEquivalentMeasurements(
        string original,
        string corrected)
    {
        Assert.True(
            ConstructionParameterRecognition.CorrectionEquivalent(
                new[] { original },
                new[] { corrected }));
    }

    [Fact]
    public void RejectsObservedSegmentBoundarySubstitution()
    {
        const string prefix =
            "primordial earth ancient stone beneath my feet " +
            "heed my call with indomitable strength and the " +
            "weight of the mountain build a small castle upon me ";

        Assert.False(
            ConstructionParameterRecognition.CorrectionEquivalent(
                new[] { prefix + "eight paces" },
                new[] { prefix + "ten paces" }));
    }

    [Theory]
    [InlineData("paces high thickness twenty let it rise", "paces high three let it rise")]
    [InlineData("wall thickness of twenty", "wall thickness of three")]
    [InlineData("radius sixty five", "radius five")]
    [InlineData("height sixty five", "height six")]
    [InlineData("thickness twenty", "thickness twenty one")]
    [InlineData("thickness twenty", "twenty")]
    [InlineData("three", "thickness twenty")]
    [InlineData("thickness of", "three")]
    [InlineData("thickness twenty thickness twenty", "thickness twenty")]
    [InlineData("radius sixty five height sixty six", "height sixty six radius sixty five")]
    public void RejectsChangedKeywordParameters(
        string original,
        string corrected)
    {
        Assert.False(
            ConstructionParameterRecognition.CorrectionEquivalent(
                new[] { original },
                new[] { corrected }));
    }

    [Theory]
    [InlineData("thickness twenty", "thickness 20")]
    [InlineData("wall thickness of twenty", "thickness twenty")]
    [InlineData("radius sixty-five", "reach sixty five")]
    [InlineData("height sixty five", "Height of 65.")]
    [InlineData("thickness three", "wall thickness of three")]
    [InlineData("thickness of", "wall thickness of")]
    [InlineData("unshakable power", "unshakeable power")]
    public void AllowsEquivalentKeywordParameters(
        string original,
        string corrected)
    {
        Assert.True(
            ConstructionParameterRecognition.CorrectionEquivalent(
                new[] { original },
                new[] { corrected }));
    }
}
