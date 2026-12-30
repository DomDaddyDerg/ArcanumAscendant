using System.Collections.Generic;
using HarmonyLib;
using System;
using System.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using ArcanumAscendant.Features.SpellFramework.Travel;
using ArcanumAscendant.Features.SpellFramework.Registration;
using ArcanumAscendant.Infrastructure.Reflection;
using ArcanumAscendant.Infrastructure.Lifecycle;

namespace ArcanumAscendant.Features.SpellFramework;

public static class SpellFrameworkPatches
{
    private const string HarmonyId =
        "arcanumascendant.spellframework";
    private static readonly object LifecycleLock = new();

    private static readonly PatchOwners Owners = new();

    private static readonly PatchOwners FailedCleanupOwners = new();

    private static bool cleanupRequired =>
        FailedCleanupOwners.Count > 0;
    private static object? serverOwner;
    private static TravelingEffectController? travelController;
    private static Harmony? harmony;
    private static ILogger? logger;
    private static SpellEffectRegistry? registry;
    private static SpellEffectDispatcher? dispatcher;


    public static void Apply(
    ICoreAPI api,
    object owner)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(owner);

        lock (LifecycleLock)
        {
            if (cleanupRequired)
            {
                throw new InvalidOperationException(
                    "Spell framework requires cleanup " +
                    "before initialization.");
            }

            if (Owners.Contains(owner))
            {
                return;
            }

            Owners.Add(owner);

            try
            {
                if (harmony is null)
                {
                    Install(api);
                }

                if (harmony is null)
                {
                    Owners.Remove(owner);
                    return;
                }

                api.Logger.Notification(
                    "[Arcanum Ascendant] Spell framework " +
                    $"owner acquired on {api.Side}. " +
                    $"Active owners: {Owners.Count}");
            }
            catch
            {
                FailedCleanupOwners.Add(owner);

                throw;
            }
        }
    }

    public static void Remove(object owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        lock (LifecycleLock)
        {
            if (!Owners.Contains(owner))
            {
                return;
            }

            try
            {
                if (ReferenceEquals(serverOwner, owner))
                {
                    ReleaseServerEffects();
                }

                if (Owners.Count == 1)
                {
                    Uninstall();
                }

                Owners.Remove(owner);

                FailedCleanupOwners.Remove(owner);
            }
            catch
            {
                FailedCleanupOwners.Add(owner);

                throw;
            }
        }
    }

    private static void Install(ICoreAPI api)
    {

        if (harmony != null)
            return;

        logger = api.Logger;

        try
        {
            Type voiceSpellsType =
                AccessTools.TypeByName("Epic.VoiceSpells")
                ?? throw new TypeLoadException(
                    "Epic.VoiceSpells");

            Type spellType =
                AccessTools.TypeByName("Epic.Spell")
                ?? throw new TypeLoadException(
                    "Epic.Spell");

            MethodInfo readMethod =
                AccessTools.Method(
                    voiceSpellsType,
                    "Read",
                    new[] { typeof(ICoreAPI) })
                ?? throw new MissingMethodException(
                    "Epic.VoiceSpells.Read");

            if (readMethod.ReturnType !=
                spellType.MakeArrayType())
            {
                throw new InvalidOperationException(
                    "Unexpected native spell catalog type.");
            }

            Type serverType =
                AccessTools.TypeByName("Epic.Server")
                ?? throw new TypeLoadException("Epic.Server");

            Type stateType =
                AccessTools.Inner(serverType, "State")
                ?? throw new TypeLoadException("Epic.Server.State");

            MethodInfo invokeMethod =
                AccessTools.Method(
                    serverType,
                    "Invoke",
                    new[]
                    {
            stateType,
            spellType,
            typeof(float)
                    })
                ?? throw new MissingMethodException(
                    "Epic.Server.Invoke");

            registry = new SpellEffectRegistry();

            dispatcher = new SpellEffectDispatcher(
                registry,
                api.Logger,
                stateType,
                spellType);

            harmony = new Harmony(HarmonyId);

            harmony.Patch(
                readMethod,
                transpiler: new HarmonyMethod(
                    typeof(SpellCatalogTranspiler),
                    nameof(SpellCatalogTranspiler.Transpile)),
                postfix: new HarmonyMethod(
                    typeof(SpellFrameworkPatches),
                    nameof(CatalogLoaded)));

            logger.Notification(
                "[Arcanum Ascendant] Spell framework registration patch applied.");

            harmony.Patch(
                invokeMethod,
                prefix: new HarmonyMethod(
                    typeof(SpellFrameworkPatches),
                    nameof(DispatchEffect)));

            logger.Notification(
                "[Arcanum Ascendant] Spell effect dispatch patch applied.");

            logger.Notification(
                $"[Arcanum Ascendant] Registered custom effects: " +
                $"{registry.Count}");

        }
        catch (Exception ex)
        {
            logger?.Error(
                "[Arcanum Ascendant] Spell framework " +
                $"initialization failed: {ex}");

            Uninstall();
        }
    }

    public static void CatalogLoaded(
        ICoreAPI __0,
        object __result)
    {
        if (__result is not Array catalog)
        {
            __0.Logger.Warning(
                "[Arcanum Ascendant] Unexpected spell catalog.");

            return;
        }

        __0.Logger.Notification(
            $"[Arcanum Ascendant] Final spell catalog " +
            $"loaded on {__0.Side}: " +
            $"{catalog.Length} spells.");
    }

    private static void Uninstall()
    {
        ReleaseServerEffects();

        harmony?.UnpatchAll(HarmonyId);

        harmony = null;
        dispatcher = null;

        registry?.Clear();
        registry = null;

        logger = null;
    }

    private static void ReleaseServerEffects()
    {
        // Disable custom effect dispatch before
        // disposing outstanding traveling effects.
        registry?.Clear();

        DisposeTravelController();

        serverOwner = null;
    }
    public static bool DispatchEffect(
        object __instance,
        object __0,
        object __1,
        float __2)
    {
        lock (LifecycleLock)
        {
            try
            {
                var activeDispatcher = dispatcher;

                if (activeDispatcher is null)
                {
                    var effectField = AccessTools.Field(
                        __1.GetType(),
                        "Effect");

                    if (effectField is null)
                    {
                        return false;
                    }

                    object? effect = effectField.GetValue(__1);

                    if (effect is null)
                    {
                        return false;
                    }

                    var typeField = AccessTools.Field(
                        effect.GetType(),
                        "Type");

                    string? effectId =
                        typeField?.GetValue(effect) as string;

                    if (string.IsNullOrWhiteSpace(effectId))
                    {
                        return false;
                    }

                    return !SpellEffectRegistry
                        .IsCustomEffect(effectId);
                }

                return activeDispatcher.AllowNativeExecution(
                    __instance,
                    __0,
                    __1,
                    __2);
            }
            catch (Exception ex)
            {
                logger?.Error(
                    $"[Arcanum Ascendant] Spell dispatch " +
                    $"failed safely: {ex}");

                return false;
            }
        }
    }

    public static void RegisterServerEffects(
    ICoreServerAPI api,
    object owner)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(owner);

        lock (LifecycleLock)
        {
            if (cleanupRequired)
            {
                throw new InvalidOperationException(
                    "Spell framework requires cleanup " +
                    "before server effect registration.");
            }

            if (!Owners.Contains(owner))
            {
                api.Logger.Error(
                    "[Arcanum Ascendant] Server does not " +
                    "own the spell framework.");

                return;
            }

            if (serverOwner is not null)
            {
                if (ReferenceEquals(serverOwner, owner))
                {
                    return;
                }

                api.Logger.Error(
                    "[Arcanum Ascendant] Another server " +
                    "owns the spell effect registry.");

                return;
            }

            serverOwner = owner;

            try
            {
                var activeRegistry = registry
                    ?? throw new InvalidOperationException(
                        "Spell effect registry is unavailable.");

                Type serverType =
                    NativeReflection.RequireType("Epic.Server");

                var controller =
                    new TravelingEffectController(api);

                travelController = controller;

                foreach (var registration in SpellRegistrations.All)
                {
                    ISpellEffectHandler handler =
                        registration.CreateServerHandler(
                            api,
                            serverType,
                            controller);

                    if (!string.Equals(
                        handler.EffectId,
                        registration.EffectId,
                        StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException(
                            "Server effect registration mismatch. " +
                            $"Expected: {registration.EffectId}, " +
                            $"actual: {handler.EffectId}.");
                    }

                    activeRegistry.Register(handler);

                    api.Logger.Notification(
                        "[Arcanum Ascendant] Registered server effect: " +
                        $"{handler.EffectId}");
                }

                api.Logger.Notification(
                    "[Arcanum Ascendant] Registered server effects: " +
                    $"{activeRegistry.Count}");
            }
            catch (Exception ex)
            {
                try
                {
                    ReleaseServerEffects();
                }
                catch (Exception cleanupError)
                {
                    FailedCleanupOwners.Add(owner);

                    throw new AggregateException(
                        "Server effect initialization and " +
                        "rollback failed.",
                        ex,
                        cleanupError);
                }

                api.Logger.Error(
                    "[Arcanum Ascendant] Server effect " +
                    $"registration failed: {ex}");
            }
        }
    }

    private static void DisposeTravelController()
    {
        if (travelController is null)
        {
            return;
        }

        try
        {
            travelController.Dispose();

            travelController = null;
        }
        catch (Exception ex)
        {
            logger?.Error(
                "[Arcanum Ascendant] Traveling effect " +
                $"controller cleanup failed: {ex}");

            throw;
        }
    }
}