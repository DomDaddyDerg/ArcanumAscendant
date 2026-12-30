using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Vintagestory.API.Common;
using ArcanumAscendant.Infrastructure.Lifecycle;

namespace ArcanumAscendant.Features.Spellcraft;

public static class SpellcraftPatches
{
    private const string HarmonyId =
        "arcanumascendant.spellcraft";
    private static readonly object LifecycleLock = new();

    private static readonly PatchOwners Owners = new();
    private static bool cleanupRequired;
    private static Harmony? harmony;
    private static ILogger? logger;
    private static IDictionary? knobs;
    private static string[]? registeredRadiusValues;
    private static string[]? registeredHeightValues;
    private static string[]? registeredThicknessValues;

    public static void Apply(ICoreAPI api, object owner)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(owner);

        lock (LifecycleLock)
        {
            if (cleanupRequired)
            {
                throw new InvalidOperationException(
                    "Spellcraft requires cleanup " +
                    "before initialization.");
            }

            if (Owners.Contains(owner))
            {
                return;
            }

            if (harmony != null)
            {
                Owners.Add(owner);
                return;
            }

            logger = api.Logger;

            Owners.Add(owner);

            try
            {
                Install();

                logger.Notification(
                    "[Arcanum Ascendant] Spellcraft patches applied.");
            }
            catch (Exception ex)
            {
                cleanupRequired = true;

                try
                {
                    RemoveInstalledPatches();

                    Owners.Remove(owner);
                }
                catch (Exception cleanupError)
                {
                    throw new AggregateException(
                        "Spellcraft initialization and " +
                        "rollback failed.",
                        ex,
                        cleanupError);
                }

                api.Logger.Error(
                    $"[Arcanum Ascendant] Spellcraft patch failed: {ex}");
            }
        }
    }
    private static void Install()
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

        if (knobs.Contains(SpellVocabulary.HeightDial))
        {
            throw new InvalidOperationException(
                "Ascendant height dial already exists.");
        }

        if (knobs.Contains(SpellVocabulary.ThicknessDial))
        {
            throw new InvalidOperationException(
                "Ascendant thickness dial already exists.");
        }

        registeredRadiusValues = Enumerable.Range(
                SpellVocabulary.MinimumRadius,
                SpellVocabulary.MaximumRadius
                    - SpellVocabulary.MinimumRadius + 1)
            .Select(n => n.ToString(
                CultureInfo.InvariantCulture))
            .ToArray();

        registeredHeightValues = Enumerable.Range(
                SpellVocabulary.MinimumHeight,
                SpellVocabulary.MaximumHeight
                    - SpellVocabulary.MinimumHeight + 1)
            .Select(n => n.ToString(
                CultureInfo.InvariantCulture))
            .ToArray();

        registeredThicknessValues = Enumerable.Range(
                SpellVocabulary.MinimumThickness,
                SpellVocabulary.MaximumThickness
                    - SpellVocabulary.MinimumThickness + 1)
            .Select(n => n.ToString(
                CultureInfo.InvariantCulture))
            .ToArray();

        knobs.Add(
            SpellVocabulary.RadiusDial,
            registeredRadiusValues);

        knobs.Add(
            SpellVocabulary.HeightDial,
            registeredHeightValues);

        knobs.Add(
            SpellVocabulary.ThicknessDial,
            registeredThicknessValues);

        harmony = new Harmony(HarmonyId);

        harmony.Patch(
            loadMethod,
            postfix: new HarmonyMethod(
                typeof(SpellcraftPatches),
                nameof(VocabularyLoaded)));

        Type bookType =
            AccessTools.TypeByName("Epic.FreeBook")
            ?? throw new TypeLoadException(
                "Epic.FreeBook");

        MethodInfo readMethod =
            AccessTools.Method(
                bookType,
                "Read",
                new[] { typeof(IReadOnlyList<string>) })
            ?? throw new MissingMethodException(
                "Epic.FreeBook.Read");

        SavedVerseRecognitionPatch.Apply(
            harmony,
            readMethod);

        Type snapType =
            AccessTools.TypeByName("Epic.FreeSnap")
            ?? throw new TypeLoadException(
                "Epic.FreeSnap");

        MethodInfo wholeMethod =
            AccessTools.Method(
                snapType,
                "Whole",
                new[]
                {
                typeof(string[]),
                typeof(bool)
                })
            ?? throw new MissingMethodException(
                "Epic.FreeSnap.Whole");

        harmony.Patch(
            wholeMethod,
            postfix: new HarmonyMethod(
                typeof(SpellcraftPatches),
                nameof(ProtectConstructionParameters)));

        Type sharpEarType =
            AccessTools.TypeByName("Epic.SharpEar")
            ?? throw new TypeLoadException(
                "Epic.SharpEar");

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

        logger?.Notification(
            "[Arcanum Ascendant] Numerical speech normalization applied.");

        logger?.Notification(
            "[Arcanum Ascendant] Construction parameter " +
            "speech protection applied.");

        logger?.Notification(
            $"[Arcanum Ascendant] Registered " +
            $"{registeredRadiusValues.Length} radius dial values.");

        logger?.Notification(
            $"[Arcanum Ascendant] Registered " +
            $"{registeredHeightValues.Length} height dial values.");

        logger?.Notification(
            $"[Arcanum Ascendant] Registered " +
            $"{registeredThicknessValues.Length} thickness dial values.");

        logger?.Notification(
            "[Arcanum Ascendant] Saved-verse parameter " +
            "recognition guard applied.");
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
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Vocabulary registration failed: {ex}");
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

            if (Owners.Count > 1)
            {
                Owners.Remove(owner);
                return;
            }

            RemoveInstalledPatches();

            Owners.Remove(owner);
        }
    }

    private static void RemoveInstalledPatches()
    {
        cleanupRequired = true;

        var errors = new List<Exception>();

        try
        {
            harmony?.UnpatchAll(HarmonyId);

            harmony = null;
        }
        catch (Exception ex)
        {
            logger?.Error(
                $"[Arcanum Ascendant] Spellcraft unpatching failed: {ex}");

            throw;
        }

        try
        {
            UnregisterDial(
                SpellVocabulary.RadiusDial,
                registeredRadiusValues);

            registeredRadiusValues = null;
        }
        catch (Exception ex)
        {
            errors.Add(ex);
        }

        try
        {
            UnregisterDial(
                SpellVocabulary.HeightDial,
                registeredHeightValues);

            registeredHeightValues = null;
        }
        catch (Exception ex)
        {
            errors.Add(ex);
        }

        try
        {
            UnregisterDial(
                SpellVocabulary.ThicknessDial,
                registeredThicknessValues);

            registeredThicknessValues = null;
        }
        catch (Exception ex)
        {
            errors.Add(ex);
        }

        if (errors.Count > 0)
        {
            throw new AggregateException(
                "Spellcraft dial cleanup failed.",
                errors);
        }

        knobs = null;
        logger = null;

        cleanupRequired = false;
    }

    private static void UnregisterDial(
        string dial,
        string[]? registeredValues)
    {
        if (knobs == null ||
            registeredValues == null ||
            !knobs.Contains(dial))
        {
            return;
        }

        if (ReferenceEquals(
            knobs[dial],
            registeredValues))
        {
            knobs.Remove(dial);
        }
    }

    public static void NormalizeSpeechNumbers(ref string __0)
    {
        __0 = SpeechNormalization.NormalizeNumbers(__0);
    }

    public static void ProtectConstructionParameters(
        string[] __0,
        ref string[] __result)
    {
        try
        {
            if (__0 == null || __result == null)
                return;

            if (ConstructionParameterRecognition.CorrectionEquivalent(
                __0,
                __result))
            {
                return;
            }

            logger?.Notification(
                "[Arcanum Ascendant] Speech correction rejected: " +
                "construction parameters or measurements changed.");

            __result = __0;
        }
        catch (Exception ex)
        {
            logger?.Error(
                "[Arcanum Ascendant] Construction parameter " +
                $"protection failed: {ex}");
        }
    }

}