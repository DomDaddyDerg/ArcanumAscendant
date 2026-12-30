using ArcanumAscendant.Features.SpellFramework.Visuals;

namespace ArcanumAscendant.Features.Utility.Extinguish;

internal static class ExtinguishVisualEvents
{
    public static TravelingSpellVisualEvents All { get; } =
        TravelingSpellVisualEvents.FromPrefix(
            ExtinguishMetadata.SpellId);
}
