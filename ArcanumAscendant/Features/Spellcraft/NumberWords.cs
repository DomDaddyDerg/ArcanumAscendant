
using System;

namespace ArcanumAscendant.Features.Spellcraft;

public static class NumberWords
{
    private static readonly string[] Units =
    {
        "zero", "one", "two", "three", "four",
        "five", "six", "seven", "eight", "nine",
        "ten", "eleven", "twelve", "thirteen",
        "fourteen", "fifteen", "sixteen",
        "seventeen", "eighteen", "nineteen"
    };

    private static readonly string[] Tens =
    {
        "", "", "twenty", "thirty", "forty",
        "fifty", "sixty", "seventy", "eighty",
        "ninety"
    };

    public static string ToEnglish(int number)
    {
        if (number < 0 || number > 999)
        {
            throw new ArgumentOutOfRangeException(
                nameof(number));
        }

        if (number < 20)
        {
            return Units[number];
        }

        if (number < 100)
        {
            int remainder = number % 10;

            return remainder == 0
                ? Tens[number / 10]
                : $"{Tens[number / 10]} {Units[remainder]}";
        }

        int hundreds = number / 100;
        int remaining = number % 100;

        return remaining == 0
            ? $"{Units[hundreds]} hundred"
            : $"{Units[hundreds]} hundred {ToEnglish(remaining)}";
    }
}

