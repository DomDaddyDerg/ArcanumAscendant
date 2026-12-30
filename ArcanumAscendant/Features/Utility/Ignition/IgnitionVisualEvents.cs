using ArcanumAscendant.Features.SpellFramework.Visuals;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal static class IgnitionVisualEvents
{
    public static TravelingSpellVisualEvents All { get; } =
        TravelingSpellVisualEvents.FromPrefix(
            IgnitionMetadata.SpellId);
}