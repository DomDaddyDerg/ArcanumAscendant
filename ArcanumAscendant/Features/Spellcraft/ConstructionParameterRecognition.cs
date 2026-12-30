using System;
using System.Collections.Generic;
using System.Linq;
using static ArcanumAscendant.Features.Spellcraft.NumericSpeech;

namespace ArcanumAscendant.Features.Spellcraft;

public static class ConstructionParameterRecognition
{
    private sealed record ParameterPhrase(
        string[] Tokens,
        string Dial,
        string Value);

    private static readonly ParameterPhrase[] Phrases =
        SpellVocabulary.GetEntries()
            .Select(entry =>
            {
                int separator = entry.Key.IndexOf(':');

                return new ParameterPhrase(
                    entry.Phrase.Split(
                        ' ',
                        StringSplitOptions.RemoveEmptyEntries),
                    entry.Key[..separator],
                    entry.Key[(separator + 1)..]);
            })
            .OrderByDescending(entry => entry.Tokens.Length)
            .ToArray();

    private static readonly IReadOnlyDictionary<string, string>
        MeasurementUnits =
            new Dictionary<string, string>(
                StringComparer.Ordinal)
            {
                ["pace"] = "paces",
                ["paces"] = "paces",
                ["step"] = "steps",
                ["steps"] = "steps",
                ["block"] = "blocks",
                ["blocks"] = "blocks"
            };

    private static bool MatchesCompleteParameter(
        string[] tokens,
        int start,
        ParameterPhrase phrase)
    {
        return MatchesCompletePhrase(
            tokens,
            start,
            phrase.Tokens);
    }

    public static IReadOnlyDictionary<string, string> Extract(
        IEnumerable<string> speech)
    {
        ArgumentNullException.ThrowIfNull(speech);

        string[] tokens = Tokenize(speech);

        var parameters = new Dictionary<string, string>(
            StringComparer.Ordinal);

        for (int index = 0; index < tokens.Length; index++)
        {
            foreach (ParameterPhrase phrase in Phrases)
            {
                if (!MatchesCompleteParameter(
                    tokens, index, phrase))
                {
                    continue;
                }

                parameters[phrase.Dial] = phrase.Value;

                index += phrase.Tokens.Length - 1;

                break;
            }
        }

        return parameters;
    }

    public static bool Equivalent(
        IReadOnlyDictionary<string, string> first,
        IReadOnlyDictionary<string, string> second)
    {
        return first.Count == second.Count &&
            first.All(parameter =>
                second.TryGetValue(
                    parameter.Key,
                    out string? value) &&
                string.Equals(
                    parameter.Value,
                    value,
                    StringComparison.Ordinal));
    }

    public static string? FindIncompleteParameter(
        IEnumerable<string> speech)
    {
        string[] tokens = Tokenize(speech);

        for (int index = 0; index < tokens.Length; index++)
        {
            ParameterPhrase? complete =
                Phrases.FirstOrDefault(
                    phrase => MatchesCompleteParameter(
                        tokens, index, phrase));

            if (complete != null)
            {
                index += complete.Tokens.Length - 1;
                continue;
            }

            if (index + 1 >= tokens.Length)
            {
                continue;
            }

            string? parameter = tokens[index] switch
            {
                "radius" or "reach" => "radius",
                "height" => "height",
                "thickness" => "thickness",
                _ => null
            };

            if (parameter != null)
            {
                int numberIndex = index + 1;

                if (numberIndex < tokens.Length &&
                    tokens[numberIndex] == "of")
                {
                    numberIndex++;
                }

                if (numberIndex < tokens.Length &&
                    IsNumberToken(tokens[numberIndex]))
                {
                    return
                        $"Incomplete or unsupported fortress {parameter}. " +
                        $"Specify a supported numerical {parameter}.";
                }
            }

            string unit = tokens[index];
            string direction = tokens[index + 1];

            bool distanceUnit =
                unit is "pace" or "paces" or "step" or "steps";

            bool thicknessUnit =
                distanceUnit || unit is "block" or "blocks";

            if (distanceUnit &&
                direction is "outward" or "out")
            {
                return "Incomplete fortress radius. " +
                    "Specify a supported numerical radius.";
            }

            if (distanceUnit &&
                direction is "high" or "upward" or "up")
            {
                return "Incomplete fortress height. " +
                    "Specify a supported numerical height.";
            }

            if (thicknessUnit && direction == "thick")
            {
                return "Incomplete fortress wall thickness. " +
                    "Specify a supported numerical thickness.";
            }

            if (distanceUnit &&
                Matches(tokens, index + 1,
                    new[] { "around", "me" }))
            {
                return "Incomplete fortress radius. " +
                    "Specify a supported numerical radius.";
            }

            if (distanceUnit &&
                (Matches(tokens, index + 1,
                    new[] { "toward", "the", "heavens" }) ||
                 Matches(tokens, index + 1,
                    new[] { "towards", "the", "heavens" })))
            {
                return "Incomplete fortress height. " +
                    "Specify a supported numerical height.";
            }
        }

        return null;
    }

    public static IReadOnlyList<string> ExtractMeasurements(
        IEnumerable<string> speech)
    {
        return NumericSpeech.ExtractMeasurements(
            speech,
            MeasurementUnits);
    }

    private static IReadOnlyList<string> ExtractKeywordParameters(
        IEnumerable<string> speech)
    {
        string[] tokens = Tokenize(speech);

        var parameters = new List<string>();

        for (int index = 0; index < tokens.Length; index++)
        {
            string? parameter = tokens[index] switch
            {
                "radius" or "reach" => "radius",
                "height" => "height",
                "thickness" => "thickness",
                _ => null
            };

            if (parameter == null)
            {
                continue;
            }

            int start = index + 1;

            bool hasOf =
                start < tokens.Length &&
                tokens[start] == "of";

            if (hasOf)
            {
                start++;
            }

            int end = start;

            while (end < tokens.Length &&
                IsNumberToken(tokens[end]))
            {
                end++;
            }

            if (end > start || hasOf)
            {
                parameters.Add(
                    $"{parameter}:{string.Join(" ", tokens[start..end])}");

                index = end - 1;
            }
        }

        return parameters;
    }

    public static bool CorrectionEquivalent(
        IEnumerable<string> original,
        IEnumerable<string> corrected)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(corrected);

        string[] originalWords = original.ToArray();
        string[] correctedWords = corrected.ToArray();

        if (!Equivalent(
            Extract(originalWords),
            Extract(correctedWords)))
        {
            return false;
        }

        if (!ExtractKeywordParameters(originalWords)
            .SequenceEqual(
                ExtractKeywordParameters(correctedWords),
                StringComparer.Ordinal))
        {
            return false;
        }

        return ExtractMeasurements(originalWords)
            .SequenceEqual(
                ExtractMeasurements(correctedWords),
                StringComparer.Ordinal);
    }
}