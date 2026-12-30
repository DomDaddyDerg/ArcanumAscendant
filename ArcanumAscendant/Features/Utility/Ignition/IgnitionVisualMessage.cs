
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed record IgnitionVisualMessage(
    string Kind,
    long EntityId,
    int FlightId,
    int Session,
    int Slot,
    Vec3d Position,
    Vec3d Velocity,
    float Duration,
    bool Success);
