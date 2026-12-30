using System;
using System.Collections.Generic;
using ArcanumAscendant.Features.SpellFramework.Registration;
using ArcanumAscendant.Features.Utility.Ignition;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class SpellMetadataCatalogTests
{
    [Fact]
    public void CatalogContainsRegisteredSpells()
    {
        Assert.NotEmpty(SpellMetadataCatalog.All);
    }

    [Fact]
    public void EverySpellHasValidIdentifier()
    {
        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.False(
                string.IsNullOrWhiteSpace(metadata.SpellId));

            Assert.StartsWith(
                "ascendant_",
                metadata.SpellId,
                StringComparison.Ordinal);

            Assert.True(
                metadata.SpellId.Length > "ascendant_".Length);
        }
    }

    [Fact]
    public void EveryEffectHasValidIdentifier()
    {
        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.False(
                string.IsNullOrWhiteSpace(metadata.EffectId));

            Assert.StartsWith(
                "ascendant_",
                metadata.EffectId,
                StringComparison.Ordinal);

            Assert.True(
                metadata.EffectId.Length > "ascendant_".Length);
        }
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

    [Fact]
    public void EverySpellHasRecognitionRules()
    {
        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.NotNull(metadata.Recognition);
        }
    }

    [Fact]
    public void EverySpellCanBeRetrievedByIdentifier()
    {
        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.True(
                SpellMetadataCatalog.TryGet(
                    metadata.SpellId,
                    out var result));

            Assert.Same(metadata, result);
        }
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

    [Fact]
    public void SpellLookupIsCaseSensitive()
    {
        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.False(
                SpellMetadataCatalog.TryGet(
                    metadata.SpellId.ToUpperInvariant(),
                    out _));
        }
    }

    [Fact]
    public void CatalogContainsIgnitionMetadata()
    {
        Assert.Contains(
            IgnitionMetadata.Definition,
            SpellMetadataCatalog.All);
    }

    [Fact]
    public void IgnitionIdentifiersRemainStable()
    {
        Assert.Equal(
            "ascendant_ignite",
            IgnitionMetadata.Definition.SpellId);

        Assert.Equal(
            "ascendant_ignite",
            IgnitionMetadata.Definition.EffectId);

        Assert.Equal(
            "ignite",
            IgnitionMetadata.Definition.DefinitionName);
    }

    [Fact]
    public void IgnitionLookupReturnsCanonicalMetadata()
    {
        Assert.True(
            SpellMetadataCatalog.TryGet(
                IgnitionMetadata.SpellId,
                out var metadata));

        Assert.Same(
            IgnitionMetadata.Definition,
            metadata);
    }
}