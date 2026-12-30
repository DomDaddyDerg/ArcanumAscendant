namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed record TravelingSpellAnimationSettings(
    int MaximumActiveFlights = 128,
    float MaximumDuration = 4.5f,
    float ConfirmationGracePeriod = 0.5f,
    double MaximumSpeed = 8.0,
    double MaximumDistance = 8.05);