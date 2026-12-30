using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Construction;

public static partial class ConstructionPatches
{
    [ThreadStatic]
    private static FortressConstructionPlan? activeBuildPlan;
    private const string HarmonyId =
        "arcanumascendant.construction";
    private static readonly object LifecycleLock = new();

    private static object? serverOwner;

    private static bool cleanupRequired;
    private static Harmony? harmony;
    private static ConstructionConfig config = new();
    private static MethodInfo? planGetter;
    private static ICoreServerAPI? serverApi;
    private static MethodInfo? dialGetter;
    private static MethodInfo? levelGetter;
    private static MethodInfo? sizeGetter;
    public static void Apply(
    ICoreServerAPI api,
    ConstructionConfig settings,
    object owner)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(owner);

        lock (LifecycleLock)
        {
            if (cleanupRequired)
            {
                throw new InvalidOperationException(
                    "Construction patches require cleanup before initialization.");
            }

            if (serverOwner != null)
            {
                if (ReferenceEquals(serverOwner, owner))
                {
                    return;
                }

                throw new InvalidOperationException(
                    "Construction patches already belong to another server.");
            }

            if (!settings.Enabled)
            {
                api.Logger.Notification(
                    "[Arcanum Ascendant] Construction patches disabled.");

                return;
            }

            serverOwner = owner;
            config = settings;
            serverApi = api;

            try
            {
                Install();

                api.Logger.Notification(
                    "[Arcanum Ascendant] Construction planning, " +
                    "payment and execution patches applied.");
            }
            catch (Exception ex)
            {
                api.Logger.Error(
                    $"[Arcanum Ascendant] Construction patch failed: {ex}");

                RemoveInstalledPatches();
            }
        }
    }
    private static void Install()
    {
        Type serverType =
            AccessTools.TypeByName("Epic.Server")
            ?? throw new TypeLoadException(
                "Epic.Server");

        Type weaveType =
            AccessTools.TypeByName("Epic.FreeWeave")
            ?? throw new TypeLoadException(
                "Epic.FreeWeave");

        MethodInfo buildMethod =
            AccessTools.Method(
                serverType,
                "Build",
                new[]
                {
                typeof(IServerPlayer),
                weaveType
                })
            ?? throw new MissingMethodException(
                "Epic.Server.Build");

        planGetter =
            AccessTools.PropertyGetter(
                weaveType,
                "Plan")
            ?? throw new MissingMethodException(
                "Epic.FreeWeave.get_Plan");

        dialGetter =
            AccessTools.Method(
                weaveType,
                "Dial",
                new[] { typeof(string) })
            ?? throw new MissingMethodException(
                "Epic.FreeWeave.Dial");

        levelGetter =
            AccessTools.PropertyGetter(
                weaveType,
                "Level")
            ?? throw new MissingMethodException(
                "Epic.FreeWeave.get_Level");

        sizeGetter =
            AccessTools.PropertyGetter(
                weaveType,
                "Size")
            ?? throw new MissingMethodException(
                "Epic.FreeWeave.get_Size");

        harmony = new Harmony(HarmonyId);

        harmony.Patch(
            buildMethod,
            prefix: new HarmonyMethod(
                typeof(ConstructionPatches),
                nameof(BuildPrefix)),
            postfix: new HarmonyMethod(
                typeof(ConstructionPatches),
                nameof(BuildPostfix)),
            transpiler: new HarmonyMethod(
                typeof(ConstructionPatches),
                nameof(BuildTranspiler)),
            finalizer: new HarmonyMethod(
                typeof(ConstructionPatches),
                nameof(BuildFinalizer)));

        ApplyPaymentPatch(serverType);
    }
    public static void Remove(object owner)
    {
        ArgumentNullException.ThrowIfNull(owner);

        lock (LifecycleLock)
        {
            if (!ReferenceEquals(serverOwner, owner))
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
        }
        catch (Exception ex)
        {
            serverApi?.Logger.Error(
                $"[Arcanum Ascendant] Construction unpatching failed: {ex}");

            throw;
        }

        harmony = null;

        activeBuildPlan = null;

        planGetter = null;
        dialGetter = null;
        levelGetter = null;
        sizeGetter = null;

        payMethod = null;
        gatheredMethod = null;
        refuseMethod = null;

        messageTextField = null;
        releasePlayerField = null;
        speechTalkField = null;
        talkWordsField = null;

        config = new ConstructionConfig();

        serverApi = null;
        serverOwner = null;

        cleanupRequired = false;
    }
    public static int CalculateRadius(
    int radius,
    int minimum,
    int maximum,
    string plan)
    {
        if (plan != "fort")
        {
            return Math.Clamp(
                radius,
                minimum,
                maximum);
        }

        FortressConstructionPlan approved =
            activeBuildPlan
            ?? throw new InvalidOperationException(
                "Fortress construction has no active approval.");


        serverApi?.Logger.Notification(
            $"[Arcanum Ascendant] Fortress calculation: " +
            $"Raw radius={radius}, " +
            $"Approved radius={approved.Radius}, " +
            $"Approved height={approved.Height}, " +
            $"Approved thickness={approved.Thickness}, " +
            $"Approved blocks={approved.BlockCount}");


        return approved.Radius;
    }

    public static int CalculateHeight(int originalHeight)
    {
        FortressConstructionPlan approved =
            activeBuildPlan
            ?? throw new InvalidOperationException(
                "Fortress construction has no active approval.");

        serverApi?.Logger.Notification(
            $"[Arcanum Ascendant] Fortress height calculation: " +
            $"Original height={originalHeight}, " +
            $"Approved height={approved.Height}");

        return approved.Height;
    }



    public static IEnumerable<CodeInstruction> BuildTranspiler(
        IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = instructions.ToList();

        MethodInfo clampMethod = AccessTools.Method(
            typeof(Math),
            nameof(Math.Clamp),
            new[] { typeof(int), typeof(int), typeof(int) }
        );

        MethodInfo replacement = AccessTools.Method(
            typeof(ConstructionPatches),
            nameof(CalculateRadius)
        );

        List<int> matches = new();

        for (int i = 8; i < codes.Count; i++)
        {
            if (codes[i].Calls(clampMethod)
                && codes[i - 1].LoadsConstant(18L)
                && codes[i - 2].LoadsConstant(3L)
                && codes[i - 3].operand is MethodInfo method
                && method.Name == "<Build>g__Z|0"
                && codes[i - 4].opcode == OpCodes.Add
                && codes[i - 5].opcode == OpCodes.Mul
                && codes[i - 6].opcode == OpCodes.Ldc_R8
                && Equals(codes[i - 6].operand, 0.9d)
                && codes[i - 8].opcode == OpCodes.Ldc_R8
                && Equals(codes[i - 8].operand, 3.0d))
            {
                matches.Add(i);
            }
        }

        if (matches.Count != 1)
        {
            throw new InvalidOperationException(
                $"Expected one fortress radius calculation, " +
                $"but found {matches.Count}."
            );
        }

        int index = matches[0];

        CodeInstruction loadWeave =
            new CodeInstruction(OpCodes.Ldarg_2);

        loadWeave.labels.AddRange(codes[index].labels);
        loadWeave.blocks.AddRange(codes[index].blocks);

        codes[index].labels.Clear();
        codes[index].blocks.Clear();

        codes[index].opcode = OpCodes.Call;
        codes[index].operand = replacement;

        codes.InsertRange(index, new[]
        {
        loadWeave,
        new CodeInstruction(OpCodes.Callvirt, planGetter)
    });


        // Apply the approved fortress height.
        PatchFortressHeight(codes);

        // Apply the approved fortress wall thickness.
        PatchFortressThickness(codes);

        // Prevent short branch overflow after IL insertion.
        ExpandShortBranches(codes);

        return codes;

    }

    public static bool BuildPrefix(
    IServerPlayer __0,
    object __1,
    ref int __result,
    out FortressConstructionPlan? __state)
    {
        __state = null;

        try
        {
            if (!IsFortressWeave(__1))
            {
                return true;
            }

            FortressConstructionParameters parameters =
                ReadFortressParameters(__1);

            __state = ConstructionExecutionContext.Current?
                .TakeMatching(
                    __0.PlayerUID,
                    parameters.Level,
                    parameters.Size,
                    parameters.RequestedRadius,
                    parameters.RequestedHeight,
                    parameters.RequestedThickness);

            if (__state == null)
            {
                serverApi?.Logger.Warning(
                    "[Arcanum Ascendant] Fortress construction blocked: " +
                    "No matching construction approval.");

                __result = 0;

                return false;
            }

            activeBuildPlan = __state;

            return true;
        }
        catch (Exception ex)
        {
            activeBuildPlan = null;

            serverApi?.Logger.Error(
                $"[Arcanum Ascendant] Construction approval failed: {ex}");

            __result = 0;

            return false;
        }
    }
    public static void BuildPostfix(
    int __result,
    FortressConstructionPlan? __state)
    {
        if (__state == null)
        {
            return;
        }

        bool matches =
            __state.BlockCount == __result;


        serverApi?.Logger.Notification(
            $"[Arcanum Ascendant] Geometry verification: " +
            $"Radius={__state.Radius}, " +
            $"Height={__state.Height}, " +
            $"Thickness={__state.Thickness}, " +
            $"Approved blocks={__state.BlockCount}, " +
            $"Actual queue={__result}, " +
            $"Match={matches}");


        if (!matches)
        {
            serverApi?.Logger.Warning(
                "[Arcanum Ascendant] Construction geometry " +
                "differs from the approved plan.");
        }
    }
    public static Exception? BuildFinalizer(
    Exception? __exception,
    FortressConstructionPlan? __state)
    {
        if (__state != null)
        {
            activeBuildPlan = null;
        }

        return __exception;
    }

    private static void PatchFortressHeight(
        List<CodeInstruction> codes)
    {
        var matches = new List<int>();

        for (int i = 6; i < codes.Count - 1; i++)
        {
            if (codes[i].opcode != OpCodes.Callvirt)
            {
                continue;
            }

            if (codes[i].operand is not MethodInfo method ||
                method.Name != "<Build>g__Z|0" ||
                method.ReturnType != typeof(int))
            {
                continue;
            }

            if (codes[i - 6].opcode != OpCodes.Ldloc_0 ||
                codes[i - 5].opcode != OpCodes.Ldc_R8 ||
                !codes[i - 5].LoadsConstant(3.0) ||
                codes[i - 4].opcode != OpCodes.Ldloc_S ||
                codes[i - 3].opcode != OpCodes.Ldc_R8 ||
                !codes[i - 3].LoadsConstant(0.5) ||
                codes[i - 2].opcode != OpCodes.Mul ||
                codes[i - 1].opcode != OpCodes.Add ||
                codes[i + 1].opcode != OpCodes.Stloc_S)
            {
                continue;
            }

            matches.Add(i);
        }

        if (matches.Count != 1)
        {
            throw new InvalidOperationException(
                $"Expected exactly one fortress height " +
                $"calculation, but found {matches.Count}.");
        }

        MethodInfo calculateHeight =
            AccessTools.Method(
                typeof(ConstructionPatches),
                nameof(CalculateHeight))
            ?? throw new MissingMethodException(
                nameof(CalculateHeight));

        codes.Insert(
            matches[0] + 1,
            new CodeInstruction(
                OpCodes.Call,
                calculateHeight));
    }

    private static bool SameLocal(
        CodeInstruction first,
        CodeInstruction second,
        Type expectedType)
    {
        return first.operand is LocalBuilder firstLocal
            && second.operand is LocalBuilder secondLocal
            && firstLocal.LocalIndex == secondLocal.LocalIndex
            && firstLocal.LocalType == expectedType
            && secondLocal.LocalType == expectedType;
    }


}