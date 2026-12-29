
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ArcanumAscendant.Features.Construction;

public static partial class ConstructionPatches
{
    public static double CalculateInnerBoundary(
        double originalBoundary,
        string plan)
    {
        // Preserve the original geometry of domes
        // and any other non-fortress construction.
        if (plan != "fort")
        {
            return originalBoundary;
        }

        FortressConstructionPlan approved =
            activeBuildPlan
            ?? throw new InvalidOperationException(
                "Fortress construction has no active approval.");

        return originalBoundary
            - (approved.Thickness - 1);
    }

    private static void PatchFortressThickness(
        List<CodeInstruction> codes)
    {
        var matches = new List<int>();

        for (int i = 10; i < codes.Count - 1; i++)
        {
            // Match the native inner boundary:
            // distance <= radius - 0.8
            if (codes[i].opcode != OpCodes.Sub ||
                codes[i - 1].opcode != OpCodes.Ldc_R8 ||
                !Equals(codes[i - 1].operand, 0.8d) ||
                codes[i - 2].opcode != OpCodes.Conv_R8 ||
                codes[i - 3].opcode != OpCodes.Ldloc_S ||
                codes[i - 4].opcode != OpCodes.Ldloc_S)
            {
                continue;
            }

            // Match the preceding outer boundary:
            // distance > radius + 0.4
            if (codes[i - 5].opcode != OpCodes.Bgt &&
                codes[i - 5].opcode != OpCodes.Bgt_S)
            {
                continue;
            }

            if (codes[i - 6].opcode != OpCodes.Add ||
                codes[i - 7].opcode != OpCodes.Ldc_R8 ||
                !Equals(codes[i - 7].operand, 0.4d) ||
                codes[i - 8].opcode != OpCodes.Conv_R8 ||
                codes[i - 9].opcode != OpCodes.Ldloc_S ||
                codes[i - 10].opcode != OpCodes.Ldloc_S)
            {
                continue;
            }

            if (codes[i + 1].opcode != OpCodes.Ble &&
                codes[i + 1].opcode != OpCodes.Ble_S)
            {
                continue;
            }

            // Both boundaries must use the same radius
            // and distance locals.
            if (!SameLocal(
                    codes[i - 3],
                    codes[i - 9],
                    typeof(int)) ||
                !SameLocal(
                    codes[i - 4],
                    codes[i - 10],
                    typeof(double)))
            {
                continue;
            }

            if (codes[i - 5].operand is not Label outerSkip ||
                codes[i + 1].operand is not Label innerSkip)
            {
                continue;
            }

            // Distinct Harmony labels may refer to the
            // same destination instruction.
            int outerTargetIndex = codes.FindIndex(
                instruction => instruction.labels.Contains(outerSkip));

            int innerTargetIndex = codes.FindIndex(
                instruction => instruction.labels.Contains(innerSkip));

            if (outerTargetIndex < 0 ||
                innerTargetIndex < 0 ||
                outerTargetIndex != innerTargetIndex)
            {
                continue;
            }

            matches.Add(i);
        }

        if (matches.Count != 1)
        {
            throw new InvalidOperationException(
                $"Expected exactly one fortress inner " +
                $"boundary calculation, but found " +
                $"{matches.Count}.");
        }

        MethodInfo calculateBoundary =
            AccessTools.Method(
                typeof(ConstructionPatches),
                nameof(CalculateInnerBoundary))
            ?? throw new MissingMethodException(
                nameof(CalculateInnerBoundary));

        // The original inner boundary is already
        // on the evaluation stack.
        codes.InsertRange(
            matches[0] + 1,
            new[]
            {
                new CodeInstruction(
                    OpCodes.Ldarg_2),

                new CodeInstruction(
                    OpCodes.Callvirt,
                    planGetter!),

                new CodeInstruction(
                    OpCodes.Call,
                    calculateBoundary)
            });
    }
}
