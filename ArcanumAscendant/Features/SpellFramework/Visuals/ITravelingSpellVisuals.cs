using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal interface ITravelingSpellVisuals
{
    int CreateFlightId();

    void Launch(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        int flightId,
        Vec3d origin,
        Vec3d velocity,
        float duration);

    void Arrive(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        int flightId,
        Vec3d position);

    void Cancel(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        int flightId,
        Vec3d position);

    void Fail(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        Vec3d position);
}