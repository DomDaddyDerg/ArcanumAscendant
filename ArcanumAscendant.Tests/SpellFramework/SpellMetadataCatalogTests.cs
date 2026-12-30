
using System;
using System.Collections.Generic;
using System.Linq;
using ArcanumAscendant.Features.SpellFramework.Registration;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class SpellMetadataCatalogTests
{
    public static IEnumerable<object[]> RegisteredSpells =>
        SpellMetadataCatalog.All.Select(
            metadata => new object[] { metadata.SpellId });

    public static TheoryData<int, string, string, string>
        StableSpellContracts => new()
        {
            {
                0,
                "ascendant_ignite",
                "ascendant_ignite",
                "ignite"
            },
            {
                1,
                "ascendant_extinguish",
                "ascendant_extinguish",
                "extinguish"
            }
        };

    [Fact]
    public void CatalogContainsRegisteredSpells()
    {
        Assert.NotEmpty(SpellMetadataCatalog.All);
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void SpellHasValidIdentifier(string spellId)
    {
        var metadata = GetMetadata(spellId);

        AssertValidIdentifier(metadata.SpellId);
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void EffectHasValidIdentifier(string spellId)
    {
        var metadata = GetMetadata(spellId);

        AssertValidIdentifier(metadata.EffectId);
    }

    [Fact]
    public void SpellIdentifiersAreUnique()
    {
        var identifiers = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.True(
                identifiers.Add(metadata.SpellId),
                $"Duplicate spell ID: {metadata.SpellId}");
        }
    }

    [Fact]
    public void EffectIdentifiersAreUnique()
    {
        var identifiers = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.True(
                identifiers.Add(metadata.EffectId),
                $"Duplicate effect ID: {metadata.EffectId}");
        }
    }

    [Fact]
    public void DefinitionNamesArePresentAndUnique()
    {
        var names = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.False(
                string.IsNullOrWhiteSpace(
                    metadata.DefinitionName));

            Assert.True(
                names.Add(metadata.DefinitionName),
                $"Duplicate definition: {metadata.DefinitionName}");
        }
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void SpellHasRecognitionRules(string spellId)
    {
        Assert.NotNull(GetMetadata(spellId).Recognition);
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void LookupReturnsCanonicalMetadata(string spellId)
    {
        var expected = Assert.Single(
            SpellMetadataCatalog.All,
            metadata => metadata.SpellId == spellId);

        Assert.Same(expected, GetMetadata(spellId));
    }

    [Fact]
    public void UnknownSpellIsNotRegistered()
    {
        Assert.False(
            SpellMetadataCatalog.TryGet(
                "ascendant_nonexistent_test_spell",
                out var metadata));

        Assert.Null(metadata);
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void SpellLookupIsCaseSensitive(string spellId)
    {
        Assert.False(
            SpellMetadataCatalog.TryGet(
                spellId.ToUpperInvariant(),
                out _));
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void EmptySpeechIsRejected(string spellId)
    {
        Assert.False(
            GetMetadata(spellId).Recognition.Allows(
                Array.Empty<string>()));
    }

    [Theory]
    [MemberData(nameof(StableSpellContracts))]
    public void PublishedSpellContractRemainsStable(
        int catalogPosition,
        string spellId,
        string effectId,
        string definitionName)
    {
        Assert.InRange(
            catalogPosition,
            0,
            SpellMetadataCatalog.All.Count - 1);

        var metadata =
            SpellMetadataCatalog.All[catalogPosition];

        Assert.Equal(spellId, metadata.SpellId);
        Assert.Equal(effectId, metadata.EffectId);
        Assert.Equal(definitionName, metadata.DefinitionName);

        Assert.Same(metadata, GetMetadata(spellId));
    }

    [Fact]
    public void EverySpellHasAStableContract()
    {
        var expectedIds = StableSpellContracts
            .Select(row => (string)row[1])
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        var actualIds = SpellMetadataCatalog.All
            .Select(metadata => metadata.SpellId)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedIds, actualIds);
    }

    private static SpellMetadata GetMetadata(string spellId)
    {
        Assert.True(
            SpellMetadataCatalog.TryGet(
                spellId,
                out var metadata),
            $"Spell is missing from catalog: {spellId}");

        Assert.NotNull(metadata);

        return metadata!;
    }

    private static void AssertValidIdentifier(string identifier)
    {
        Assert.False(
            string.IsNullOrWhiteSpace(identifier));

        Assert.StartsWith(
            "ascendant_",
            identifier,
            StringComparison.Ordinal);

        Assert.True(
            identifier.Length > "ascendant_".Length);
    }

    [Fact]
    public void CatalogPreservesCanonicalSpellDefinitions()
    {
        Assert.Same(
            ArcanumAscendant.Features.Utility.Ignition
                .IgnitionMetadata.Definition,
            GetMetadata("ascendant_ignite"));

        Assert.Same(
            ArcanumAscendant.Features.Utility.Extinguish
                .ExtinguishMetadata.Definition,
            GetMetadata("ascendant_extinguish"));
    }

}
