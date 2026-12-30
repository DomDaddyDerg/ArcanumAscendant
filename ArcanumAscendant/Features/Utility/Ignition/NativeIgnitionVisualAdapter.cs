
using System;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class NativeIgnitionVisualAdapter
{
    public const string LaunchEvent =
        "ascendant_ignite_launch";

    public const string ArrivalEvent =
        "ascendant_ignite_arrive";

    public const string CancelEvent =

        "ascendant_ignite_cancel";
    public const string FailureEvent =
    "ascendant_ignite_fail";
    private static int nextFlightId;

    private readonly MethodInfo notifyMethod;

    public NativeIgnitionVisualAdapter(Type serverType)
    {
        notifyMethod = AccessTools.Method(
            serverType,
            "Notify",
            new[]
            {
                typeof(IServerPlayer),
                typeof(string),
                typeof(int),
                typeof(int),
                typeof(Vec3d),
                typeof(Vec3d),
                typeof(float),
                typeof(bool),
                typeof(int),
                typeof(float)
            })
            ?? throw new MissingMethodException(
                serverType.FullName,
                "Notify");

        if (notifyMethod.IsStatic ||
            notifyMethod.ReturnType != typeof(void))
        {
            throw new InvalidOperationException(
                "Unexpected native Notify method signature.");
        }
    }

    public int CreateFlightId()
    {
        return Interlocked.Increment(
            ref nextFlightId);
    }

    public void Launch(
        object nativeServer,
        IServerPlayer player,
        int session,
        int slot,
        int flightId,
        Vec3d origin,
        Vec3d velocity,
        float duration)
    {
        Send(
            nativeServer,
            player,
            LaunchEvent,
            session,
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
        int session,
        int slot,
        int flightId,
        Vec3d position)
    {
        Send(
            nativeServer,
            player,
            ArrivalEvent,
            session,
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
        int session,
        int slot,
        int flightId,
        Vec3d position)
    {
        Send(
            nativeServer,
            player,
            CancelEvent,
            session,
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
    int session,
    int slot,
    Vec3d position)
    {
        Send(
            nativeServer,
            player,
            FailureEvent,
            session,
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
        int session,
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
                session,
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
