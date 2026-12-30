using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace ArcanumAscendant.Features.Spellcraft;

public static class SavedVerseRecognitionPatch
{
    private static FieldInfo? spellField;
    private static FieldInfo? verseField;
    private static FieldInfo? spellIdField;

    public static void Apply(
        Harmony harmony,
        MethodInfo readMethod)
    {
        Type bookType = readMethod.DeclaringType
            ?? throw new InvalidOperationException(
                "Unable to resolve FreeBook type.");

        Type entryType =
            AccessTools.Inner(bookType, "Entry")
            ?? throw new TypeLoadException(
                "Epic.FreeBook.Entry");

        spellField =
            AccessTools.Field(entryType, "Spell")
            ?? throw new MissingFieldException(
                "Epic.FreeBook.Entry.Spell");

        verseField =
            AccessTools.Field(entryType, "Verse")
            ?? throw new MissingFieldException(
                "Epic.FreeBook.Entry.Verse");

        spellIdField =
            AccessTools.Field(spellField.FieldType, "Id")
            ?? throw new MissingFieldException(
                "Epic.Spell.Id");

        harmony.Patch(
            readMethod,
            transpiler: new HarmonyMethod(
                typeof(SavedVerseRecognitionPatch),
                nameof(ReadTranspiler)));
    }

    public static bool AllowVerseCandidate(
        object entry,
        IReadOnlyList<string> speech)
    {
        object spell = spellField!.GetValue(entry)
            ?? throw new InvalidOperationException(
                "Missing candidate spell.");

        string id = spellIdField!.GetValue(spell) as string
            ?? throw new InvalidOperationException(
                "Missing candidate spell ID.");

        // Protect Free Magic from unrelated Ascendant
        // verse candidates before native scoring.
        if (id.StartsWith(
            "ascendant_",
            StringComparison.Ordinal))
        {
            return AscendantVerseRecognition.Allows(
                id,
                speech);
        }

        // Preserve native spell recognition.
        if (!id.StartsWith(
            "own:",
            StringComparison.Ordinal))
        {
            return true;
        }

        string[] verse =
            verseField!.GetValue(entry) as string[]
            ?? throw new InvalidOperationException(
                "Missing saved spell verse.");

        var savedParameters =
            ConstructionParameterRecognition.Extract(verse);

        var spokenParameters =
            ConstructionParameterRecognition.Extract(speech);

        // Saved spells without construction parameters
        // remain eligible unless explicit parameters
        // have been introduced into the spoken verse.
        return ConstructionParameterRecognition.Equivalent(
            savedParameters,
            spokenParameters);
    }

    public static IEnumerable<CodeInstruction> ReadTranspiler(
        IEnumerable<CodeInstruction> instructions,
        MethodBase __originalMethod)
    {
        var codes = instructions.ToList();

        MethodInfo guardMethod =
            AccessTools.Method(
                typeof(SavedVerseRecognitionPatch),
                nameof(AllowVerseCandidate))
            ?? throw new MissingMethodException(
                nameof(AllowVerseCandidate));

        var locals = __originalMethod
            .GetMethodBody()?.LocalVariables
            ?? throw new InvalidOperationException(
                "Unable to inspect FreeBook.Read locals.");

        Type entryType = spellField!.DeclaringType!;

        if (locals.Count <= 17 ||
            locals[17].LocalType != entryType)
        {
            throw new InvalidOperationException(
                "Unexpected FreeBook.Read candidate local.");
        }

        var matches = new List<int>();

        for (int i = 2; i < codes.Count - 6; i++)
        {
            if (codes[i].opcode != OpCodes.Blt ||
                codes[i - 1].opcode != OpCodes.Ldc_I4_2)
            {
                continue;
            }

            if (codes[i + 1].opcode != OpCodes.Ldloc_0 ||
                codes[i + 2].opcode != OpCodes.Ldfld ||
                codes[i + 2].operand is not FieldInfo field ||
                field.Name != "t" ||
                field.FieldType != typeof(string[]) ||
                codes[i + 3].opcode != OpCodes.Ldloc_2 ||
                codes[i + 4].opcode != OpCodes.Ldloc_S ||
                codes[i + 5].opcode != OpCodes.Ldfld ||
                codes[i + 5].operand is not FieldInfo longField ||
                longField.Name != "Long" ||
                longField.DeclaringType != entryType)
            {
                continue;
            }

            matches.Add(i);
        }

        if (matches.Count != 1)
        {
            throw new InvalidOperationException(
                $"Expected one saved-verse injection point; " +
                $"found {matches.Count}.");
        }

        int branchIndex = matches[0];

        if (codes[branchIndex].operand is not Label skipCandidate)
        {
            throw new InvalidOperationException(
                "Unable to resolve candidate skip branch.");
        }

        // Reuse the native instruction that loads
        // the candidate from local variable 17.
        var candidateLoad = new CodeInstruction(
            codes[branchIndex + 4].opcode,
            codes[branchIndex + 4].operand);

        codes.InsertRange(
            branchIndex + 1,
            new[]
            {
                candidateLoad,

                new CodeInstruction(OpCodes.Ldarg_1),

                new CodeInstruction(
                    OpCodes.Call,
                    guardMethod),

                new CodeInstruction(
                    OpCodes.Brfalse,
                    skipCandidate)
            });

        return codes;
    }
}