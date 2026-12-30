using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed record TravelingSpellVisualMessage(
    string Kind,
    long EntityId,
    int FlightId,
    int Session,
    int Slot,
    Vec3d Position,
    Vec3d Velocity,
    float Duration,
    bool Success);