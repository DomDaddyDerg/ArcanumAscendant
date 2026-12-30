
using System.Globalization;
using System.Text.RegularExpressions;

namespace ArcanumAscendant.Features.Spellcraft;

public static class SpeechNormalization
{
    private static readonly Regex NumericPattern =
        new Regex(
            @"(?<![\p{L}\p{N}])[0-9]+(?![\p{L}\p{N}])",
            RegexOptions.Compiled |
            RegexOptions.CultureInvariant);

    public static string NormalizeNumbers(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        return NumericPattern.Replace(text, match =>
        {
            if (!int.TryParse(
                match.Value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int number))
            {
                return match.Value;
            }

            if (number < 0 || number > 999)
                return match.Value;

            return NumberWords.ToEnglish(number);
        });
    }
}

