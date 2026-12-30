using System;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal interface ITravelingSpellRenderer
{
    void PrepareLaunch(
        object nativeClient,
        long entityId);

    object? GetStage(
        object nativeClient);

    Action<TravelingSpellAnimationFrame> CreateFlightRenderer(
        object nativeClient,
        object stage);

    void RenderArrival(
        object nativeClient,
        Vec3d position);

    void RenderCancellation(
        object nativeClient,
        Vec3d position);

    void RenderFailure(
        object nativeClient,
        Vec3d position);
}