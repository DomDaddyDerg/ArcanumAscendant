
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;

namespace ArcanumAscendant.Features.SpellFramework;

internal static class SpellCatalogExtender
{
    private static readonly string[] Definitions =
    {
        "ignite"
    };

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
            AccessTools.Field(spellType, "Id")
            ?? throw new MissingFieldException(
                spellType.FullName,
                "Id");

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

        foreach (string definition in Definitions)
        {
            object spell = SpellDefinitionLoader.Load(
                api,
                definition,
                spellType);

            string id = GetSpellId(spell, idField);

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
}
