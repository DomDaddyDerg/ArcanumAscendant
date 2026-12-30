using System;
using System.Collections.Generic;
using System.Reflection;
using ArcanumAscendant.Features.SpellFramework.Registration;
using ArcanumAscendant.Infrastructure.Reflection;
using Vintagestory.API.Common;

namespace ArcanumAscendant.Features.SpellFramework;

internal static class SpellCatalogExtender
{
    public static Array Extend(
        Array nativeCatalog,
        ICoreAPI api)
    {
        ArgumentNullException.ThrowIfNull(nativeCatalog);
        ArgumentNullException.ThrowIfNull(api);

        Type spellType =
            nativeCatalog.GetType().GetElementType()
            ?? throw new InvalidOperationException(
                "Unable to determine native spell type.");

        FieldInfo idField =
            NativeReflection.RequireField(
                spellType,
                "Id",
                typeof(string));

        var knownIds = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (object? spell in nativeCatalog)
        {
            if (spell is null)
            {
                throw new InvalidOperationException(
                    "Native catalog contains a null spell.");
            }

            string id = GetSpellId(spell, idField);

            if (!knownIds.Add(id))
            {
                throw new InvalidOperationException(
                    $"Duplicate native spell ID: {id}");
            }
        }

        var additions = new List<object>();

        foreach (var registration in SpellRegistrations.All)
        {
            object spell = SpellDefinitionLoader.Load(
                api,
                registration.DefinitionName,
                spellType);

            string id = GetSpellId(spell, idField);

            if (!string.Equals(
                id,
                registration.SpellId,
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Spell definition ID mismatch. " +
                    $"Expected: {registration.SpellId}, " +
                    $"actual: {id}.");
            }

            ValidateEffectId(
                spell,
                spellType,
                registration);

            if (!knownIds.Add(id))
            {
                throw new InvalidOperationException(
                    $"Duplicate custom spell ID: {id}");
            }

            additions.Add(spell);
        }

        Array extendedCatalog = Array.CreateInstance(
            spellType,
            nativeCatalog.Length + additions.Count);

        Array.Copy(
            nativeCatalog,
            extendedCatalog,
            nativeCatalog.Length);

        for (int i = 0; i < additions.Count; i++)
        {
            int slot = nativeCatalog.Length + i;

            extendedCatalog.SetValue(
                additions[i],
                slot);

            api.Logger.Notification(
                $"[Arcanum Ascendant] Appended custom spell " +
                $"{GetSpellId(additions[i], idField)} " +
                $"at slot {slot} on {api.Side}.");
        }

        api.Logger.Notification(
            $"[Arcanum Ascendant] Extended spell catalog " +
            $"on {api.Side}: {nativeCatalog.Length} native, " +
            $"{additions.Count} custom, " +
            $"{extendedCatalog.Length} total.");

        return extendedCatalog;
    }

    private static string GetSpellId(
        object spell,
        FieldInfo idField)
    {
        string? id = idField.GetValue(spell) as string;

        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidOperationException(
                "Spell definition has no valid identifier.");
        }

        return id;
    }

    private static void ValidateEffectId(
        object spell,
        Type spellType,
        SpellRegistration registration)
    {
        FieldInfo effectField = spellType.GetField(
            "Effect",
            BindingFlags.Instance |
            BindingFlags.Public |
            BindingFlags.NonPublic)
            ?? throw new MissingFieldException(
                spellType.FullName,
                "Effect");

        object effect = effectField.GetValue(spell)
            ?? throw new InvalidOperationException(
                $"Missing effect for {registration.SpellId}.");

        FieldInfo typeField =
            NativeReflection.RequireField(
                effectField.FieldType,
                "Type",
                typeof(string));

        string? effectId =
            typeField.GetValue(effect) as string;

        if (!string.Equals(
            effectId,
            registration.EffectId,
            StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Spell effect ID mismatch for " +
                $"{registration.SpellId}. " +
                $"Expected: {registration.EffectId}, " +
                $"actual: {effectId}.");
        }
    }
}