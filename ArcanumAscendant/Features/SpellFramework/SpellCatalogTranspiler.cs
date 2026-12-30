using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Vintagestory.API.Common;

namespace ArcanumAscendant.Features.SpellFramework;

internal static class SpellCatalogTranspiler
{
    public static IEnumerable<CodeInstruction> Transpile(
        IEnumerable<CodeInstruction> instructions)
    {
        var codes = instructions.ToList();

        Type spellType =
            AccessTools.TypeByName("Epic.Spell")
            ?? throw new TypeLoadException("Epic.Spell");

        Type catalogType = spellType.MakeArrayType();

        Type silentCastingType =
            AccessTools.TypeByName("Epic.SilentCasting")
            ?? throw new TypeLoadException(
                "Epic.SilentCasting");

        MethodInfo learnMethod =
            AccessTools.Method(
                silentCastingType,
                "Learn",
                new[] { catalogType })
            ?? throw new MissingMethodException(
                "Epic.SilentCasting.Learn");

        MethodInfo extendMethod =
            AccessTools.Method(
                typeof(SpellCatalogExtender),
                nameof(SpellCatalogExtender.Extend),
                new[]
                {
                    typeof(Array),
                    typeof(ICoreAPI)
                })
            ?? throw new MissingMethodException(
                "SpellCatalogExtender.Extend");

        var matches = new List<int>();

        for (int i = 1; i < codes.Count; i++)
        {
            if (codes[i].Calls(learnMethod))
            {
                matches.Add(i);
            }
        }

        if (matches.Count != 1)
        {
            throw new InvalidOperationException(
                "Expected exactly one native " +
                "SilentCasting.Learn call.");
        }

        int learnIndex = matches[0];
        int insertionIndex = learnIndex - 1;

        if (codes[insertionIndex].opcode != OpCodes.Dup)
        {
            throw new InvalidOperationException(
                "Unexpected native spell catalog IL.");
        }

        if (codes[insertionIndex].blocks.Count != 0 ||
            codes[learnIndex].blocks.Count != 0 ||
            codes[learnIndex].labels.Count != 0)
        {
            throw new InvalidOperationException(
                "Unexpected control flow around " +
                "native catalog integration point.");
        }

        var loadApi = new CodeInstruction(
            OpCodes.Ldarg_1);

        loadApi.labels.AddRange(
            codes[insertionIndex].labels);

        codes[insertionIndex].labels.Clear();

        codes.InsertRange(
            insertionIndex,
            new[]
            {
                loadApi,

                new CodeInstruction(
                    OpCodes.Call,
                    extendMethod),

                new CodeInstruction(
                    OpCodes.Castclass,
                    catalogType)
            });

        return codes;
    }
}
