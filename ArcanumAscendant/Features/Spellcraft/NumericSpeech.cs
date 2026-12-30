using System;
using System.Collections.Generic;
using System.Linq;

namespace ArcanumAscendant.Features.Spellcraft;

internal static class NumericSpeech
{
    private static readonly string[][] NumberFragments =
        Enumerable.Range(0, 1000)
            .Select(number =>
                Tokenize(
                    new[] { NumberWords.ToEnglish(number) }))
            .OrderByDescending(tokens => tokens.Length)
            .ToArray();

    private static readonly HashSet<string> NumberTokens =
        NumberFragments
            .SelectMany(tokens => tokens)
            .ToHashSet(StringComparer.Ordinal);

    public static string[] Tokenize(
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

    public static bool IsNumberToken(string token)
    {
        return NumberTokens.Contains(token) ||
            token.All(char.IsDigit);
    }

    public static bool Matches(
        string[] speech,
        int start,
        string[] phrase)
    {
        if (start < 0 ||
            start > speech.Length ||
            phrase.Length > speech.Length - start)
        {
            return false;
        }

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

    public static bool MatchesCompletePhrase(
        string[] tokens,
        int start,
        string[] phrase)
    {
        if (phrase.Length == 0 ||
            !Matches(tokens, start, phrase))
        {
            return false;
        }

        int end = start + phrase.Length;

        if (IsNumberToken(phrase[0]) &&
            start > 0 &&
            IsNumberToken(tokens[start - 1]))
        {
            return false;
        }

        if (IsNumberToken(phrase[^1]) &&
            end < tokens.Length &&
            IsNumberToken(tokens[end]))
        {
            return false;
        }

        return true;
    }

    public static IReadOnlyList<string> ExtractMeasurements(
        IEnumerable<string> speech,
        IReadOnlyDictionary<string, string> units)
    {
        ArgumentNullException.ThrowIfNull(speech);
        ArgumentNullException.ThrowIfNull(units);

        string[] tokens = Tokenize(speech);

        var measurements = new List<string>();

        for (int index = 0; index < tokens.Length; index++)
        {
            foreach (string[] number in NumberFragments)
            {
                int unitIndex = index + number.Length;

                if (unitIndex >= tokens.Length)
                {
                    continue;
                }

                if (!Matches(tokens, index, number))
                {
                    continue;
                }

                if (!units.TryGetValue(
                    tokens[unitIndex],
                    out string? unit))
                {
                    continue;
                }

                measurements.Add(
                    $"{string.Join(" ", number)} {unit}");

                index = unitIndex;

                break;
            }
        }

        return measurements;
    }
}