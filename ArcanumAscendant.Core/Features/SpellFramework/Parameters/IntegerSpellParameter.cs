using System.Globalization;

namespace ArcanumAscendant.Features.SpellFramework.Parameters;

internal static class IntegerSpellParameter
{
    public static bool IsSpecified(string? value)
    {
        return !string.IsNullOrEmpty(value);
    }

    public static IntegerParameterResult Resolve(
        string? requestedValue,
        int minimum,
        int maximum)
    {
        if (!IsSpecified(requestedValue))
        {
            return new IntegerParameterResult(
                IntegerParameterStatus.Unspecified);
        }

        if (!int.TryParse(
                requestedValue,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int value))
        {
            return new IntegerParameterResult(
                IntegerParameterStatus.Invalid);
        }

        if (value < minimum)
        {
            return new IntegerParameterResult(
                IntegerParameterStatus.BelowMinimum,
                value);
        }

        if (value > maximum)
        {
            return new IntegerParameterResult(
                IntegerParameterStatus.AboveMaximum,
                value);
        }

        return new IntegerParameterResult(
            IntegerParameterStatus.Valid,
            value);
    }
}