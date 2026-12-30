using System;
using System.Collections.Generic;
using System.Linq;

namespace ArcanumAscendant.Features.Spellcraft;

public static class AscendantVerseRecognition
{
    private static readonly Dictionary<string, string[]> Anchors =
        new(StringComparer.Ordinal)
        {
            ["ascendant_ignite"] = new[]
            {
                // English
                "embers",
                "flame",

                // Russian
                "угли",
                "пламени",

                // Ukrainian
                "жарини",
                "полум'я",
                "полум’я"
            }
        };

    public static bool Allows(
        string spellId,
        IReadOnlyList<string> speech)
    {
        ArgumentNullException.ThrowIfNull(spellId);
        ArgumentNullException.ThrowIfNull(speech);

        // Do not interfere with native or saved spells.
        if (!spellId.StartsWith(
            "ascendant_",
            StringComparison.Ordinal))
        {
            return true;
        }

        // Ascendant spells must explicitly define
        // their free-casting recognition anchors.
        if (!Anchors.TryGetValue(
            spellId,
            out string[]? anchors))
        {
            return false;
        }

        return speech.Any(word =>
            anchors.Contains(
                word,
                StringComparer.OrdinalIgnoreCase));
    }
}