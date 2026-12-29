using System;
using System.Collections.Generic;
using System.Linq;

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
                    entry.Phrase.Split(' ',
                        StringSplitOptions.RemoveEmptyEntries),
                    entry.Key[..separator],
                    entry.Key[(separator + 1)..]);
            })
            .OrderByDescending(entry => entry.Tokens.Length)
            .ToArray();

    private static readonly string[][] NumberFragments =
        Enumerable.Range(0, 1000)
            .Select(number =>
                Tokenize(new[] { NumberWords.ToEnglish(number) }))
            .OrderByDescending(tokens => tokens.Length)
            .ToArray();

    private static readonly HashSet<string> NumberTokens =
        NumberFragments
            .SelectMany(tokens => tokens)
            .ToHashSet(StringComparer.Ordinal);

    private static bool IsNumberToken(string token)
    {
        return NumberTokens.Contains(token) ||
            token.All(char.IsDigit);
    }

    private static bool MatchesCompleteParameter(
        string[] tokens,
        int start,
        ParameterPhrase phrase)
    {
        if (!Matches(tokens, start, phrase.Tokens))
            return false;

        int end = start + phrase.Tokens.Length;

        // Prevent matching the suffix of a larger number.
        if (IsNumberToken(phrase.Tokens[0]) &&
            start > 0 &&
            IsNumberToken(tokens[start - 1]))
        {
            return false;
        }

        // Prevent matching the prefix of a larger number.
        if (IsNumberToken(phrase.Tokens[^1]) &&
            end < tokens.Length &&
            IsNumberToken(tokens[end]))
        {
            return false;
        }

        return true;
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

    private static string[] Tokenize(
        IEnumerable<string> speech)
    {
        ArgumentNullException.ThrowIfNull(speech);

        string normalized =
            SpeechNormalization.NormalizeNumbers(
                string.Join(" ", speech))
            .Replace('-', ' ')
            .ToLowerInvariant();

        return normalized.Split(
            new[]
            {
                ' ', '\t', '\r', '\n',
                ',', '.', '!', '?', ';', ':'
            },
            StringSplitOptions.RemoveEmptyEntries);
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

    private static bool Matches(
        string[] speech,
        int start,
        string[] phrase)
    {
        if (start + phrase.Length > speech.Length)
            return false;

        for (int index = 0; index < phrase.Length; index++)
        {
            if (!string.Equals(
                speech[start + index],
                phrase[index],
                StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    public static string? FindIncompleteParameter(
        IEnumerable<string> speech)
    {
        string[] tokens = Tokenize(speech);

        for (int index = 0; index < tokens.Length; index++)
        {
            // Skip complete, supported parameter expressions.
            ParameterPhrase? complete = Phrases.FirstOrDefault(
                phrase => MatchesCompleteParameter(
                    tokens, index, phrase));

            if (complete != null)
            {
                index += complete.Tokens.Length - 1;
                continue;
            }

            if (index + 1 >= tokens.Length)
                continue;
            // Reject unsupported keyword-first numerical parameters.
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
                    return $"Incomplete or unsupported fortress {parameter}. " +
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
        string[] tokens = Tokenize(speech);

        var measurements = new List<string>();

        for (int index = 0; index < tokens.Length; index++)
        {
            foreach (string[] number in NumberFragments)
            {
                int unitIndex = index + number.Length;

                if (unitIndex >= tokens.Length)
                    continue;

                if (!Matches(tokens, index, number))
                    continue;

                string? unit = tokens[unitIndex] switch
                {
                    "pace" or "paces" => "paces",
                    "step" or "steps" => "steps",
                    "block" or "blocks" => "blocks",
                    _ => null
                };

                if (unit == null)
                    continue;

                measurements.Add(
                    $"{string.Join(" ", number)} {unit}");

                index = unitIndex;

                break;
            }
        }

        return measurements;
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
                continue;

            int start = index + 1;
            bool hasOf = start < tokens.Length && tokens[start] == "of";

            if (hasOf)
                start++;

            int end = start;

            while (end < tokens.Length && IsNumberToken(tokens[end]))
                end++;

            // Preserve explicit numerical intent, even outside the vocabulary.
            // Also preserve an unfinished "keyword of" expression.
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
