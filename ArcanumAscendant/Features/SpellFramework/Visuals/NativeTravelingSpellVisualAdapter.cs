using System;
using System.Reflection;
using System.Threading;
using ArcanumAscendant.Infrastructure.Reflection;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class NativeTravelingSpellVisualAdapter
    : ITravelingSpellVisuals
{
    private static int nextFlightId;

    private readonly MethodInfo notifyMethod;
    private readonly TravelingSpellVisualEvents events;

    public NativeTravelingSpellVisualAdapter(
        Type serverType,
        TravelingSpellVisualEvents events)
    {
        ArgumentNullException.ThrowIfNull(serverType);
        ArgumentNullException.ThrowIfNull(events);

        this.events = events;

        notifyMethod = NativeReflection.RequireMethod(
            serverType,
            "Notify",
            typeof(void),
            false,
            typeof(IServerPlayer),
            typeof(string),
            typeof(int),
            typeof(int),
            typeof(Vec3d),
            typeof(Vec3d),
            typeof(float),
            typeof(bool),
            typeof(int),
            typeof(float));
    }

    public int CreateFlightId()
    {
        return Interlocked.Increment(ref nextFlightId);
    }

    public void Launch(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        int flightId,
        Vec3d origin,
        Vec3d velocity,
        float duration)
    {
        Send(
            nativeServer,
            player,
            events.Launch,
            sessionId,
            slot,
            flightId,
            origin,
            velocity,
            duration,
            false);
    }

    public void Arrive(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        int flightId,
        Vec3d position)
    {
        Send(
            nativeServer,
            player,
            events.Arrival,
            sessionId,
            slot,
            flightId,
            position,
            new Vec3d(),
            0f,
            true);
    }

    public void Cancel(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        int flightId,
        Vec3d position)
    {
        Send(
            nativeServer,
            player,
            events.Cancel,
            sessionId,
            slot,
            flightId,
            position,
            new Vec3d(),
            0f,
            false);
    }

    public void Fail(
        object nativeServer,
        IServerPlayer player,
        int sessionId,
        int slot,
        Vec3d position)
    {
        Send(
            nativeServer,
            player,
            events.Failure,
            sessionId,
            slot,
            0,
            position,
            new Vec3d(),
            0f,
            false);
    }

    private void Send(
        object nativeServer,
        IServerPlayer player,
        string kind,
        int sessionId,
        int slot,
        int flightId,
        Vec3d position,
        Vec3d velocity,
        float duration,
        bool success)
    {
        notifyMethod.Invoke(
            nativeServer,
            new object[]
            {
                player,
                kind,
                sessionId,
                slot,
                position,
                velocity,
                duration,
                success,
                flightId,
                0f
            });
    }
}