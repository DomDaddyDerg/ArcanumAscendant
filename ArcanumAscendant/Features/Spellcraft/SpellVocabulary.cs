
using System.Collections.Generic;
using System.Globalization;

namespace ArcanumAscendant.Features.Spellcraft;

public static class SpellVocabulary
{
    public const string RadiusDial = "ascendant_radius";
    public const string HeightDial = "ascendant_height";
    public const string ThicknessDial = "ascendant_thickness";

    public const int MinimumRadius = 3;
    public const int MaximumRadius = 64;

    public const int MinimumHeight = 3;
    public const int MaximumHeight = 64;

    public const int MinimumThickness = 1;
    public const int MaximumThickness = 16;

    private static readonly string[] RadiusPatterns =
    {
        "{0} paces outward",
        "{0} paces out",
        "{0} paces around me",
        "{0} steps outward",
        "{0} steps out",
        "{0} steps around me",
        "reach {0}",
        "radius {0}",
        "radius of {0}"
    };

    private static readonly string[] HeightPatterns =
    {
        "{0} paces high",
        "{0} paces upward",
        "{0} paces up",
        "{0} paces toward the heavens",
        "{0} paces towards the heavens",
        "{0} steps high",
        "{0} steps upward",
        "{0} steps up",
        "rise {0} paces",
        "height {0}",
        "height of {0}"
    };

    private static readonly string[] ThicknessPatterns =
    {
        "{0} paces thick",
        "{0} steps thick",
        "{0} blocks thick",
        "thickness {0}",
        "thickness of {0}",
        "wall thickness {0}",
        "wall thickness of {0}"
    };

    public static IEnumerable<(
        string Phrase,
        string Role,
        string Key)> GetEntries()
    {
        foreach (var entry in GetDialEntries(
            RadiusDial,
            MinimumRadius,
            MaximumRadius,
            RadiusPatterns))
        {
            yield return entry;
        }

        foreach (var entry in GetDialEntries(
            HeightDial,
            MinimumHeight,
            MaximumHeight,
            HeightPatterns))
        {
            yield return entry;
        }

        foreach (var entry in GetDialEntries(
            ThicknessDial,
            MinimumThickness,
            MaximumThickness,
            ThicknessPatterns))
        {
            yield return entry;
        }
        // Support natural singular thickness phrases.
        yield return ("one pace thick", "dial", $"{ThicknessDial}:1");
        yield return ("one step thick", "dial", $"{ThicknessDial}:1");
        yield return ("one block thick", "dial", $"{ThicknessDial}:1");
    }

    private static IEnumerable<(
        string Phrase,
        string Role,
        string Key)> GetDialEntries(
            string dial,
            int minimum,
            int maximum,
            IEnumerable<string> patterns)
    {
        for (int number = minimum;
             number <= maximum;
             number++)
        {
            string words = NumberWords.ToEnglish(number);

            string value = number.ToString(
                CultureInfo.InvariantCulture);

            foreach (string pattern in patterns)
            {
                string phrase = string.Format(
                    CultureInfo.InvariantCulture,
                    pattern,
                    words);

                yield return (
                    phrase,
                    "dial",
                    $"{dial}:{value}");
            }
        }
    }
}
