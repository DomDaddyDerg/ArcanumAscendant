
using System;
using System.Collections.Generic;
using ArcanumAscendant.Features.Utility.Ignition;
using ArcanumAscendant.Features.Utility.Extinguish;

namespace ArcanumAscendant.Features.SpellFramework.Registration;

internal static class SpellMetadataCatalog
{
    public static IReadOnlyList<SpellMetadata> All { get; } =
        Array.AsReadOnly(
            new[]
            {
                IgnitionMetadata.Definition,
                ExtinguishMetadata.Definition
            });

    private static readonly Dictionary<string, SpellMetadata>
        BySpellId = CreateLookup();

    private static Dictionary<string, SpellMetadata>
        CreateLookup()
    {
        var lookup =
            new Dictionary<string, SpellMetadata>(
                StringComparer.Ordinal);

        foreach (var metadata in All)
        {
            ArgumentNullException.ThrowIfNull(metadata);
            ArgumentNullException.ThrowIfNull(
                metadata.Recognition);

            if (string.IsNullOrWhiteSpace(
                metadata.SpellId))
            {
                throw new InvalidOperationException(
                    "Spell metadata has no identifier.");
            }

            if (!metadata.SpellId.StartsWith(
                "ascendant_",
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"Invalid Ascendant spell ID: " +
                    metadata.SpellId);
            }

            if (!lookup.TryAdd(
                metadata.SpellId,
                metadata))
            {
                throw new InvalidOperationException(
                    $"Duplicate spell metadata: " +
                    metadata.SpellId);
            }
        }

        return lookup;
    }

    public static bool TryGet(
        string spellId,
        out SpellMetadata? metadata)
    {
        return BySpellId.TryGetValue(
            spellId,
            out metadata);
    }
}
