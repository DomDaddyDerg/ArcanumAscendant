

using System.Collections.Generic;
using System.Globalization;

namespace ArcanumAscendant.Features.Spellcraft;

public static class SpellVocabulary
{
    public const string RadiusDial = "ascendant_radius";

    public const int MinimumRadius = 3;
    public const int MaximumRadius = 64;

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

    public static IEnumerable<(
        string Phrase,
        string Role,
        string Key)> GetEntries()
    {
        for (int radius = MinimumRadius;
             radius <= MaximumRadius;
             radius++)
        {
            string number = NumberWords.ToEnglish(radius);

            string value = radius.ToString(
                CultureInfo.InvariantCulture);

            foreach (string pattern in RadiusPatterns)
            {
                string phrase = string.Format(
                    CultureInfo.InvariantCulture,
                    pattern,
                    number);

                yield return (
                    phrase,
                    "dial",
                    $"{RadiusDial}:{value}");
            }
        }
    }
}

