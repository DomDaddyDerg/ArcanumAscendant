using ArcanumAscendant.Features.Spellcraft;
using Xunit;

namespace ArcanumAscendant.Tests;

public class ConstructionParameterIntegrityTests
{
    [Theory]
    [InlineData("eight paces outward")]
    [InlineData("8 paces outward")]
    [InlineData("twenty four paces outward")]
    [InlineData("twenty-four paces outward")]
    [InlineData("six paces high")]
    [InlineData("twelve paces toward the heavens")]
    [InlineData("twelve paces towards the heavens")]
    [InlineData("five steps upward")]
    [InlineData("two paces thick")]
    [InlineData("one pace thick")]
    [InlineData("three blocks thick")]
    [InlineData("five steps thick")]
    [InlineData("radius eight")]
    [InlineData("height six")]
    [InlineData("wall thickness two")]
    [InlineData("eight paces outward six paces high and two paces thick")]
    [InlineData("let it rise with unshakable power")]
    [InlineData("build a small castle upon me")]
    [InlineData("Ascendant Citadel so be it")]
    [InlineData("")]
    public void CompleteOrUnspecifiedParametersAreAccepted(
        string speech)
    {
        string? result =
            ConstructionParameterRecognition
                .FindIncompleteParameter(speech.Split(' '));

        Assert.Null(result);
    }

    [Theory]
    [InlineData("paces outward")]
    [InlineData("paces out")]
    [InlineData("steps outward")]
    [InlineData("steps out")]
    [InlineData("paces around me")]
    [InlineData("steps around me")]
    [InlineData("paces outward six paces high")]
    [InlineData("paces outward six paces high and two paces thick")]
    public void IncompleteRadiusIsRejected(string speech)
    {
        string? result =
            ConstructionParameterRecognition
                .FindIncompleteParameter(speech.Split(' '));

        Assert.NotNull(result);
        Assert.Contains("radius", result);
    }

    [Theory]
    [InlineData("paces high")]
    [InlineData("paces upward")]
    [InlineData("paces up")]
    [InlineData("steps high")]
    [InlineData("steps upward")]
    [InlineData("steps up")]
    [InlineData("paces toward the heavens")]
    [InlineData("paces towards the heavens")]
    [InlineData("eight paces outward paces high")]
    public void IncompleteHeightIsRejected(string speech)
    {
        string? result =
            ConstructionParameterRecognition
                .FindIncompleteParameter(speech.Split(' '));

        Assert.NotNull(result);
        Assert.Contains("height", result);
    }

    [Theory]
    [InlineData("paces thick")]
    [InlineData("pace thick")]
    [InlineData("steps thick")]
    [InlineData("step thick")]
    [InlineData("blocks thick")]
    [InlineData("block thick")]
    [InlineData("eight paces outward six paces high paces thick")]
    public void IncompleteThicknessIsRejected(string speech)
    {
        string? result =
            ConstructionParameterRecognition
                .FindIncompleteParameter(speech.Split(' '));

        Assert.NotNull(result);
        Assert.Contains("thickness", result);
    }

    [Fact]
    public void ObservedRecognitionFailureIsRejected()
    {
        const string speech =
            "primordial earth ancient stone beneath my feet " +
            "heed my call with indomitable strength and the " +
            "weight of the mountain build a small castle " +
            "upon me paces outward six paces high and two " +
            "paces thick let it rise with unshakable power " +
            "so be it";

        string? result =
            ConstructionParameterRecognition
                .FindIncompleteParameter(speech.Split(' '));

        Assert.NotNull(result);
        Assert.Contains("radius", result);
    }
    [Theory]
    [InlineData("twenty three paces thick", "thickness")]
    [InlineData("seventy five paces outward", "radius")]
    [InlineData("seventy eight paces high", "height")]
    [InlineData("wall thickness of twenty", "thickness")]
    [InlineData("radius sixty five", "radius")]
    [InlineData("height sixty five", "height")]
    public void UnsupportedNumericalParametersAreRejected(
    string speech,
    string parameter)
    {
        string? result =
            ConstructionParameterRecognition
                .FindIncompleteParameter(speech.Split(' '));

        Assert.NotNull(result);
        Assert.Contains(parameter, result);
    }
}