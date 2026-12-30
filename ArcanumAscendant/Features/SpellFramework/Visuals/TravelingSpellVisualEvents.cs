using System;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed record TravelingSpellVisualEvents(
    string Launch,
    string Arrival,
    string Cancel,
    string Failure)
{
    public static TravelingSpellVisualEvents FromPrefix(
        string prefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        return new TravelingSpellVisualEvents(
            $"{prefix}_launch",
            $"{prefix}_arrive",
            $"{prefix}_cancel",
            $"{prefix}_fail");
    }

    public bool Contains(string? kind)
    {
        return string.Equals(
                   kind, Launch, StringComparison.Ordinal) ||
               string.Equals(
                   kind, Arrival, StringComparison.Ordinal) ||
               string.Equals(
                   kind, Cancel, StringComparison.Ordinal) ||
               string.Equals(
                   kind, Failure, StringComparison.Ordinal);
    }
}