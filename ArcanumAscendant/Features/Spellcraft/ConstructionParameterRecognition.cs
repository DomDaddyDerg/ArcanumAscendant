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

    public static IReadOnlyDictionary<string, string> Extract(
        IEnumerable<string> speech)
    {
        ArgumentNullException.ThrowIfNull(speech);

        string normalized =
            SpeechNormalization.NormalizeNumbers(
                string.Join(" ", speech))
            .Replace('-', ' ')
            .ToLowerInvariant();

        string[] tokens = normalized.Split(
            new[]
            {
                ' ', '\t', '\r', '\n',
                ',', '.', '!', '?', ';', ':'
            },
            StringSplitOptions.RemoveEmptyEntries);

        var parameters = new Dictionary<string, string>(
            StringComparer.Ordinal);

        for (int index = 0; index < tokens.Length; index++)
        {
            foreach (ParameterPhrase phrase in Phrases)
            {
                if (!Matches(tokens, index, phrase.Tokens))
                    continue;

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
}
