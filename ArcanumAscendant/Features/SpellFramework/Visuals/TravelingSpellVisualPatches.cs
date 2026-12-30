using System;
using System.Reflection;
using ArcanumAscendant.Features.SpellFramework.Registration;
using ArcanumAscendant.Infrastructure.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal static class TravelingSpellVisualPatches
{
    private const string HarmonyId =
        "arcanumascendant.travelingspellvisuals";

    private static readonly object LifecycleLock = new();

    private static object? clientOwner;
    private static bool cleanupRequired;

    private static Harmony? harmony;
    private static ILogger? logger;

    private static TravelingSpellVisualRouter? router;

    public static void Apply(ICoreAPI api, object owner)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(owner);

        if (api.Side != EnumAppSide.Client)
        {
            return;
        }

        lock (LifecycleLock)
        {
            if (cleanupRequired)
            {
                throw new InvalidOperationException(
                    "Traveling spell visuals require cleanup " +
                    "before initialization.");
            }

            if (clientOwner != null)
            {
                if (ReferenceEquals(clientOwner, owner))
                {
                    return;
                }

                throw new InvalidOperationException(
                    "Traveling spell visuals already belong " +
                    "to another client.");
            }

            clientOwner = owner;
            logger = api.Logger;

            try
            {
                Install();

                logger.Notification(
                    "[Arcanum Ascendant] Shared traveling spell " +
                    "visual reception patch applied.");
            }
            catch (Exception ex)
            {
                logger?.Error(
                    "[Arcanum Ascendant] Traveling spell visual " +
                    $"initialization failed: {ex}");

                RemoveInstalledPatches();
            }
        }
    }

    private static void Install()
    {
        Type clientType =
            NativeReflection.RequireType("Epic.Client");

        Type messageType =
            NativeReflection.RequireType("Epic.Message");

        MethodInfo receiveMethod =
            NativeReflection.RequireMethod(
                clientType,
                "Receive",
                typeof(void),
                false,
                messageType);

        MethodInfo leaveMethod =
            NativeReflection.RequireMethod(
                clientType,
                "Leave",
                typeof(void),
                false);

        MethodInfo disposeMethod =
            NativeReflection.RequireMethod(
                clientType,
                "Dispose",
                typeof(void),
                false);

        router = new TravelingSpellVisualRouter(
            SpellRegistrations.All);

        harmony = new Harmony(HarmonyId);

        harmony.Patch(
            receiveMethod,
            prefix: new HarmonyMethod(
                typeof(TravelingSpellVisualPatches),
                nameof(ReceivePrefix)));

        var cleanupPrefix = new HarmonyMethod(
            typeof(TravelingSpellVisualPatches),
            nameof(ClientCleanupPrefix));

        harmony.Patch(
            leaveMethod,
            prefix: cleanupPrefix);

        harmony.Patch(
            disposeMethod,
            prefix: cleanupPrefix);
    }

    public static bool ReceivePrefix(
        object __instance,
        object __0)
    {
        var activeRouter = router;

        if (activeRouter is null)
        {
            return true;
        }

        bool recognized = false;

        try
        {
            recognized =
                activeRouter.RecognizesMessage(__0);

            if (!recognized)
            {
                return true;
            }

            activeRouter.TryHandle(
                __instance,
                __0);
        }
        catch (Exception ex)
        {
            logger?.Error(
                "[Arcanum Ascendant] Traveling spell " +
                $"visual message failed: {ex}");
        }

        return !recognized;
    }

    public static void ClientCleanupPrefix(
        object __instance)
    {
        try
        {
            router?.ReleaseClient(__instance);
        }
        catch (Exception ex)
        {
            logger?.Error(
                "[Arcanum Ascendant] Traveling spell " +
                $"client cleanup failed: {ex}");
        }
    }

    public static void Remove(object owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        lock (LifecycleLock)
        {
            if (!ReferenceEquals(clientOwner, owner))
            {
                return;
            }

            RemoveInstalledPatches();
        }
    }

    private static void RemoveInstalledPatches()
    {
        cleanupRequired = true;

        try
        {
            harmony?.UnpatchAll(HarmonyId);

            harmony = null;
        }
        catch (Exception ex)
        {
            logger?.Error(
                "[Arcanum Ascendant] Traveling spell " +
                $"visual unpatch failed: {ex}");

            throw;
        }

        try
        {
            router?.Dispose();
        }
        catch (Exception ex)
        {
            logger?.Error(
                "[Arcanum Ascendant] Traveling spell " +
                $"visual cleanup failed: {ex}");

            throw;
        }

        router = null;
        logger = null;
        clientOwner = null;

        cleanupRequired = false;
    }
}