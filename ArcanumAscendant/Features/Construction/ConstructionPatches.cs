using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Construction;

public static class ConstructionPatches
{
    private const string HarmonyId =
        "arcanumascendant.construction";

    private static Harmony? harmony;
    private static ConstructionConfig config = new();
    private static MethodInfo? planGetter;
    private static ICoreServerAPI? serverApi;
    private static MethodInfo? dialGetter;
    private static MethodInfo? levelGetter;
    private static MethodInfo? sizeGetter;
    public static void Apply(
        ICoreServerAPI api,
        ConstructionConfig settings)
    {
        if (!settings.Enabled)
        {
            api.Logger.Notification(
                "[Arcanum Ascendant] Construction patches disabled."
            );

            return;
        }

        config = settings;
        serverApi = api;
        try
        {
            Type serverType = AccessTools.TypeByName("Epic.Server")
                ?? throw new TypeLoadException("Epic.Server");

            Type weaveType = AccessTools.TypeByName("Epic.FreeWeave")
                ?? throw new TypeLoadException("Epic.FreeWeave");

            MethodInfo buildMethod = AccessTools.Method(
                serverType,
                "Build",
                new[] { typeof(IServerPlayer), weaveType }
            ) ?? throw new MissingMethodException(
                "Epic.Server.Build"
            );

            planGetter = AccessTools.PropertyGetter(
                weaveType,
                "Plan"
            ) ?? throw new MissingMethodException(
                "Epic.FreeWeave.get_Plan"
            );

            dialGetter = AccessTools.Method(
                weaveType,
                "Dial",
                new[] { typeof(string) })
             ?? throw new MissingMethodException("Epic.FreeWeave.Dial");

            levelGetter = AccessTools.PropertyGetter(
                weaveType, "Level")
                ?? throw new MissingMethodException(
                    "Epic.FreeWeave.get_Level");

            sizeGetter = AccessTools.PropertyGetter(
                weaveType, "Size")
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
                    nameof(BuildTranspiler)));

            api.Logger.Notification(
                "[Arcanum Ascendant] Fortress radius patch applied."
            );
        }
        catch (Exception ex)
        {
            Remove();

            api.Logger.Error(
                $"[Arcanum Ascendant] Construction patch failed: {ex}"
            );
        }
    }

    public static void Remove()
    {
        harmony?.UnpatchAll(HarmonyId);
        harmony = null;
        serverApi = null;
    }

    public static int CalculateRadius(
    int radius,
    int minimum,
    int maximum,
    string plan)
    {
        int result = FortressScaling.CalculateRadius(
            radius,
            minimum,
            maximum,
            plan,
            config
        );

        if (plan == "fort")
        {
            serverApi?.Logger.Notification(
                $"[Arcanum Ascendant] Fortress calculation: " +
                $"Raw radius={radius}, " +
                $"Original radius={Math.Clamp(radius, minimum, maximum)}, " +
                $"Expanded radius={result}, " +
                $"Multiplier={config.FortressRadiusMultiplier}, " +
                $"Maximum={config.MaxFortressRadius}"
            );
        }

        return result;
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

        return codes;
    }
    public static void BuildPrefix(object __1)
    {
        try
        {
            string? plan = planGetter?.Invoke(__1, null) as string;

            string? requestedRadius = dialGetter?.Invoke(
                __1,
                new object[] { "ascendant_radius" }) as string;

            serverApi?.Logger.Notification(
                "[Arcanum Ascendant] Construction input: Plan={0}, Requested radius={1}",
                plan ?? "unknown",
                string.IsNullOrEmpty(requestedRadius)
                    ? "automatic"
                    : requestedRadius);
        }
        catch (Exception ex)
        {
            serverApi?.Logger.Error(
                "[Arcanum Ascendant] Construction diagnostic failed: {0}",
                ex);
        }
    }
    public static void BuildPostfix(
    object __1,
    int __result)
    {
        try
        {
            string? plan =
                planGetter?.Invoke(__1, null) as string;

            if (plan != "fort")
            {
                return;
            }

            float level = Convert.ToSingle(
                levelGetter!.Invoke(__1, null));

            float size = Convert.ToSingle(
                sizeGetter!.Invoke(__1, null));

            var original = FortressBaseDimensions.Calculate(
                level, size);

            int radius = FortressScaling.CalculateRadius(
                original.Radius,
                3,
                18,
                "fort",
                config);

            int predictedBlocks = FortressGeometry.CountBlocks(
                radius,
                original.Height);

            int expectedQueue = Math.Min(
                predictedBlocks, 6000);

            bool matches = expectedQueue == __result;

            serverApi?.Logger.Notification(
                $"[Arcanum Ascendant] Geometry verification: " +
                $"Level={level:F2}, " +
                $"Size={size:F2}, " +
                $"Radius={radius}, " +
                $"Height={original.Height}, " +
                $"Predicted blocks={predictedBlocks}, " +
                $"Expected queue={expectedQueue}, " +
                $"Actual queue={__result}, " +
                $"Match={matches}");
        }
        catch (Exception ex)
        {
            serverApi?.Logger.Error(
                $"[Arcanum Ascendant] Geometry verification failed: {ex}");
        }
    }
}