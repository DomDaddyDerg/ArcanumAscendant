
using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using HarmonyLib;
using Vintagestory.API.Common;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal static class IgnitionVisualPatches
{
    private const string HarmonyId =
        "arcanumascendant.ignitionvisuals";

    private static Harmony? harmony;
    private static ILogger? logger;

    private static IgnitionVisualMessageDecoder? decoder;
    private static NativeFlameRenderer? renderer;
    private static NativeAnimationAdapter? animations;

    private static readonly ConditionalWeakTable<
        object,
        IgnitionAnimationController> controllers = new();

    public static void Apply(ICoreAPI api)
    {
        if (api.Side != EnumAppSide.Client ||
            harmony is not null)
        {
            return;
        }

        logger = api.Logger;

        try
        {
            Type clientType =
                AccessTools.TypeByName("Epic.Client")
                ?? throw new TypeLoadException(
                    "Epic.Client");

            Type messageType =
                AccessTools.TypeByName("Epic.Message")
                ?? throw new TypeLoadException(
                    "Epic.Message");

            MethodInfo receiveMethod =
                AccessTools.Method(
                    clientType,
                    "Receive",
                    new[] { messageType })
                ?? throw new MissingMethodException(
                    "Epic.Client.Receive");

            if (receiveMethod.IsStatic ||
                receiveMethod.ReturnType != typeof(void))
            {
                throw new InvalidOperationException(
                    "Unexpected native Receive method.");
            }

            MethodInfo leaveMethod =
                AccessTools.Method(
                    clientType,
                    "Leave",
                    Type.EmptyTypes)
                ?? throw new MissingMethodException(
                    "Epic.Client.Leave");

            MethodInfo disposeMethod =
                AccessTools.Method(
                    clientType,
                    "Dispose",
                    Type.EmptyTypes)
                ?? throw new MissingMethodException(
                    "Epic.Client.Dispose");

            if (leaveMethod.IsStatic ||
                disposeMethod.IsStatic ||
                leaveMethod.ReturnType != typeof(void) ||
                disposeMethod.ReturnType != typeof(void))
            {
                throw new InvalidOperationException(
                    "Unexpected native client cleanup methods.");
            }

            decoder = new IgnitionVisualMessageDecoder();
            renderer = new NativeFlameRenderer();
            animations = new NativeAnimationAdapter();

            harmony = new Harmony(HarmonyId);

            harmony.Patch(
                receiveMethod,
                prefix: new HarmonyMethod(
                    typeof(IgnitionVisualPatches),
                    nameof(ReceivePrefix)));

            logger.Notification(
                "[Arcanum Ascendant] Ignition visual " +
                "reception patch applied.");

            var cleanupPrefix = new HarmonyMethod(
                typeof(IgnitionVisualPatches),
                nameof(ClientCleanupPrefix));

            harmony.Patch(
                leaveMethod,
                prefix: cleanupPrefix);

            harmony.Patch(
                disposeMethod,
                prefix: cleanupPrefix);

        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Ignition visual " +
                $"initialization failed: {ex}");

            Remove();
        }
    }

    public static bool ReceivePrefix(
        object __instance,
        object __0)
    {
        var activeDecoder = decoder;

        if (activeDecoder is null ||
            !activeDecoder.IsIgnitionMessage(__0))
        {
            return true;
        }

        try
        {
            IgnitionVisualMessage message =
                activeDecoder.Decode(__0);

            if (renderer is null ||
                animations is null)
            {
                return false;
            }

            var controller = controllers.GetValue(
                __instance,
                _ => new IgnitionAnimationController(
                    renderer,
                    animations));

            switch (message.Kind)
            {
                case NativeIgnitionVisualAdapter.LaunchEvent:

                    controller.Launch(
                        __instance,
                        message.EntityId,
                        message.FlightId,
                        message.Position,
                        message.Velocity,
                        message.Duration);

                    break;

                case NativeIgnitionVisualAdapter.ArrivalEvent:

                    if (message.Success)
                    {
                        controller.Arrive(
                            __instance,
                            message.EntityId,
                            message.FlightId,
                            message.Position);
                    }
                    else
                    {
                        controller.Cancel(
                            __instance,
                            message.EntityId,
                            message.FlightId,
                            message.Position);
                    }

                    break;

                case NativeIgnitionVisualAdapter.CancelEvent:

                    controller.Cancel(
                        __instance,
                        message.EntityId,
                        message.FlightId,
                        message.Position);

                    break;

                case NativeIgnitionVisualAdapter.FailureEvent:

                    controller.Fail(
                        __instance,
                        message.Position);

                    break;
            }
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Ignition visual " +
                $"message failed: {ex}");
        }

        // Custom messages must not enter native dispatch.
        return false;
    }

    public static void ClientCleanupPrefix(
        object __instance)
    {
        try
        {
            ReleaseClient(__instance);
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Ignition visual " +
                $"client cleanup failed: {ex}");
        }
    }

    public static void ReleaseClient(object nativeClient)
    {
        if (controllers.TryGetValue(
            nativeClient,
            out var controller))
        {
            controller.Dispose();
            controllers.Remove(nativeClient);
        }
    }

    public static void Remove()
    {
        harmony?.UnpatchAll(HarmonyId);
        harmony = null;

        foreach (var entry in controllers)
        {
            entry.Value.Dispose();
        }

        controllers.Clear();

        decoder = null;
        renderer = null;
        animations = null;
        logger = null;
    }
}
