
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Vintagestory.API.Common;

namespace ArcanumAscendant.Features.Spellcraft;

public static class SpellcraftPatches
{
    private const string HarmonyId =
        "arcanumascendant.spellcraft";

    private static Harmony? harmony;
    private static ILogger? logger;
    private static IDictionary? knobs;
    private static string[]? registeredValues;

    public static void Apply(ICoreAPI api)
    {
        if (harmony != null)
            return;

        logger = api.Logger;

        try
        {
            Type wordsType =
                AccessTools.TypeByName("Epic.FreeWords")
                ?? throw new TypeLoadException(
                    "Epic.FreeWords");

            Type weaveType =
                AccessTools.TypeByName("Epic.FreeWeave")
                ?? throw new TypeLoadException(
                    "Epic.FreeWeave");

            MethodInfo loadMethod =
                AccessTools.Method(
                    wordsType,
                    "Load",
                    new[] { typeof(string) })
                ?? throw new MissingMethodException(
                    "Epic.FreeWords.Load");

            FieldInfo knobsField =
                AccessTools.Field(weaveType, "Knobs")
                ?? throw new MissingFieldException(
                    "Epic.FreeWeave.Knobs");

            knobs = knobsField.GetValue(null) as IDictionary
                ?? throw new InvalidOperationException(
                    "Unable to access spell dials.");

            if (knobs.Contains(SpellVocabulary.RadiusDial))
            {
                throw new InvalidOperationException(
                    "Ascendant radius dial already exists.");
            }

            registeredValues = Enumerable.Range(
                    SpellVocabulary.MinimumRadius,
                    SpellVocabulary.MaximumRadius
                    - SpellVocabulary.MinimumRadius + 1)
                .Select(n => n.ToString(
                    CultureInfo.InvariantCulture))
                .ToArray();

            knobs.Add(
                SpellVocabulary.RadiusDial,
                registeredValues);


            harmony = new Harmony(HarmonyId);

            harmony.Patch(
                loadMethod,
                postfix: new HarmonyMethod(
                    typeof(SpellcraftPatches),
                    nameof(VocabularyLoaded)));

            Type bookType =
                AccessTools.TypeByName("Epic.FreeBook")
                ?? throw new TypeLoadException("Epic.FreeBook");

            MethodInfo readMethod =
                AccessTools.Method(
                    bookType,
                    "Read",
                    new[] { typeof(IReadOnlyList<string>) })
                ?? throw new MissingMethodException(
                    "Epic.FreeBook.Read");

            harmony.Patch(
                readMethod,
                prefix: new HarmonyMethod(
                    typeof(SpellcraftPatches),
                    nameof(SpellReadPrefix)),
                postfix: new HarmonyMethod(
                    typeof(SpellcraftPatches),
                    nameof(SpellRead)));

            Type snapType =
                AccessTools.TypeByName("Epic.FreeSnap")
                ?? throw new TypeLoadException("Epic.FreeSnap");

            MethodInfo lineMethod =
                AccessTools.Method(
                    snapType,
                    "Line",
                    new[] { typeof(string[]) })
                ?? throw new MissingMethodException(
                    "Epic.FreeSnap.Line");

            harmony.Patch(
                lineMethod,
                prefix: new HarmonyMethod(
                    typeof(SpellcraftPatches),
                    nameof(SpeechCorrectionPrefix)),
                postfix: new HarmonyMethod(
                    typeof(SpellcraftPatches),
                    nameof(SpeechCorrectionPostfix)));

            Type sharpEarType =
                AccessTools.TypeByName("Epic.SharpEar")
                ?? throw new TypeLoadException("Epic.SharpEar");

            MethodInfo wordsMethod =
                AccessTools.Method(
                    sharpEarType,
                    "Words",
                    new[] { typeof(string) })
                ?? throw new MissingMethodException(
                    "Epic.SharpEar.Words");

            harmony.Patch(
                wordsMethod,
                prefix: new HarmonyMethod(
                    typeof(SpellcraftPatches),
                    nameof(NormalizeSpeechNumbers)));

            logger.Notification(
                "[Arcanum Ascendant] Numerical speech normalization applied.");

            logger.Notification(
                "[Arcanum Ascendant] Speech correction diagnostics applied.");


            logger.Notification(
                "[Arcanum Ascendant] Spell parser diagnostics applied.");
            logger.Notification(
                "[Arcanum Ascendant] Spellcraft patches applied.");

            logger.Notification(
                $"[Arcanum Ascendant] Registered " +
                $"{registeredValues.Length} radius dial values.");
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Spellcraft patch failed: {ex}");

            Remove();
        }
    }


    public static void SpellRead(
        IReadOnlyList<string> __0,
        object __result)
    {
        try
        {
            if (__0 == null || __result == null)
                return;

            logger?.Notification(
                "[Arcanum Ascendant] Speech input: " +
                string.Join(" ", __0));

            FieldInfo? dialsField =
                AccessTools.Field(
                    __result.GetType(),
                    "Dials");

            if (dialsField?.GetValue(__result)
                is not IDictionary dials)
            {
                return;
            }

            foreach (DictionaryEntry dial in dials)
            {
                logger?.Notification(
                    $"[Arcanum Ascendant] Parsed dial: " +
                    $"{dial.Key}={dial.Value}");
            }
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Spell diagnostic failed: {ex}");
        }
    }


    public static void VocabularyLoaded(object __result)
    {
        try
        {
            if (__result is not IDictionary languages)
                return;

            object? english = languages["en"];

            if (english == null)
            {
                logger?.Warning(
                    "[Arcanum Ascendant] English vocabulary not found.");

                return;
            }

            MethodInfo learnMethod =
                AccessTools.Method(
                    english.GetType(),
                    "Learn",
                    new[]
                    {
                        typeof(string),
                        typeof(string),
                        typeof(string)
                    })
                ?? throw new MissingMethodException(
                    "Epic.FreeWords.Learn");

            int count = 0;

            foreach (var entry in SpellVocabulary.GetEntries())
            {
                learnMethod.Invoke(
                    english,
                    new object[]
                    {
                        entry.Phrase,
                        entry.Role,
                        entry.Key
                    });

                count++;
            }

            logger?.Notification(
                $"[Arcanum Ascendant] Processed {count} " +
                "numerical vocabulary registrations.");

            TestVocabulary(english);
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Vocabulary registration failed: {ex}");
        }
    }

    public static void Remove()
    {
        harmony?.UnpatchAll(HarmonyId);
        harmony = null;

        if (knobs != null &&
            registeredValues != null &&
            ReferenceEquals(
                knobs[SpellVocabulary.RadiusDial],
                registeredValues))
        {
            knobs.Remove(SpellVocabulary.RadiusDial);
        }

        registeredValues = null;
        knobs = null;
        logger = null;
    }

    private static void TestVocabulary(object vocabulary)
    {
        try
        {
            MethodInfo atMethod =
                AccessTools.Method(
                    vocabulary.GetType(),
                    "At",
                    new[] { typeof(string[]), typeof(int) })
                ?? throw new MissingMethodException(
                    "Epic.FreeWords.At");

            string[] phrases =
            {
            "radius five",
            "radius twenty four",
            "radius of twenty four",
            "five paces outward",
            "twenty four paces outward",
            "twenty four paces around me",
            "reach thirty two"
        };

            foreach (string phrase in phrases)
            {
                string[] tokens = phrase.Split(' ');

                object? result = atMethod.Invoke(
                    vocabulary,
                    new object[] { tokens, 0 });

                logger?.Notification(
                    "[Arcanum Ascendant] Vocabulary test: '{0}' => {1}",
                    phrase,
                    result?.ToString() ?? "NO MATCH");
            }
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Vocabulary test failed: {ex}");
        }
    }
    public static void SpellReadPrefix(
    IReadOnlyList<string> __0)
    {
        logger?.Notification(
            "[Arcanum Ascendant] Parser entered: " +
            string.Join(" ", __0));
    }

    public static void SpeechCorrectionPrefix(string[] __0)
    {
        logger?.Notification(
            "[Arcanum Ascendant] Raw recognition: {0}",
            string.Join(" | ", __0));
    }

    public static void SpeechCorrectionPostfix(string[] __result)
    {
        logger?.Notification(
            "[Arcanum Ascendant] Corrected recognition: {0}",
            string.Join(" | ", __result));
    }

    public static void NormalizeSpeechNumbers(ref string __0)
    {
        string original = __0;

        __0 = SpeechNormalization.NormalizeNumbers(original);

        if (!string.Equals(
            original,
            __0,
            StringComparison.Ordinal))
        {
            logger?.Notification(
                "[Arcanum Ascendant] Numerical normalization: '{0}' => '{1}'",
                original,
                __0);
        }
    }

}

