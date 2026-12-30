
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using ArcanumAscendant.Features.Spellcraft;
using ArcanumAscendant.Features.SpellFramework.Registration;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class SpellDefinitionTests
{
    private const string ResourcePrefix =
        "SpellDefinitions.";

    private static readonly string[] RequiredLanguages =
    {
        "en",
        "ru",
        "uk"
    };

    public static IEnumerable<object[]> RegisteredSpells =>
        SpellMetadataCatalog.All.Select(
            metadata => new object[] { metadata.SpellId });

    [Fact]
    public void EveryRegisteredSpellHasExactlyOneDefinition()
    {
        var expected = SpellMetadataCatalog.All
            .Select(metadata =>
                ResourcePrefix +
                metadata.DefinitionName +
                ".json")
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        var actual = typeof(SpellDefinitionTests)
            .Assembly
            .GetManifestResourceNames()
            .Where(name => name.StartsWith(
                ResourcePrefix,
                StringComparison.Ordinal))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(actual);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void DefinitionIdentifiersMatchMetadata(
        string spellId)
    {
        var metadata = GetMetadata(spellId);

        using var document = LoadDefinition(metadata);

        var root = document.RootElement;

        Assert.Equal(
            metadata.SpellId,
            root.GetProperty("id").GetString());

        Assert.Equal(
            metadata.EffectId,
            root.GetProperty("effect")
                .GetProperty("type")
                .GetString());
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void DefinitionHasValidClassification(
        string spellId)
    {
        using var document =
            LoadDefinition(GetMetadata(spellId));

        var root = document.RootElement;

        AssertRequiredText(root, "element");
        AssertRequiredText(root, "tierId");

        Assert.True(
            root.GetProperty("tier").GetInt32() > 0);
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void DefinitionHasValidManaSettings(
        string spellId)
    {
        using var document =
            LoadDefinition(GetMetadata(spellId));

        var root = document.RootElement;

        Assert.InRange(
            root.GetProperty("manaReserveFraction")
                .GetDouble(),
            0.0,
            1.0);

        AssertNonNegative(root, "manaCostBase");
        AssertNonNegative(root, "manaCostExtension");
        AssertNonNegative(root, "cooldownSeconds");
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void DefinitionHasValidSpeechSettings(
        string spellId)
    {
        using var document =
            LoadDefinition(GetMetadata(spellId));

        var root = document.RootElement;

        Assert.True(
            root.GetProperty("wordTimeoutMs")
                .GetInt32() > 0);

        Assert.True(
            root.GetProperty("minSpeechDurationMs")
                .GetInt32() >= 0);

        Assert.True(
            root.GetProperty("maxSkipsAllowed")
                .GetInt32() >= 0);
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void DefinitionHasRequiredLanguages(
        string spellId)
    {
        using var document =
            LoadDefinition(GetMetadata(spellId));

        var chants =
            document.RootElement.GetProperty("chants");

        foreach (string language in RequiredLanguages)
        {
            Assert.True(
                chants.TryGetProperty(language, out _),
                $"{spellId} is missing language {language}.");
        }
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void LocalizedChantsAreComplete(
        string spellId)
    {
        using var document =
            LoadDefinition(GetMetadata(spellId));

        var chants =
            document.RootElement.GetProperty("chants");

        foreach (var language in chants.EnumerateObject())
        {
            var chant = language.Value;

            AssertRequiredText(chant, "title");
            AssertRequiredText(chant, "text");
            AssertRequiredText(chant, "triggerPhrase");

            var lines = chant.GetProperty("lines")
                .EnumerateArray()
                .Select(line => line.GetString())
                .ToArray();

            Assert.NotEmpty(lines);

            Assert.All(
                lines,
                line => Assert.False(
                    string.IsNullOrWhiteSpace(line)));

            Assert.Equal(
                NormalizeWhitespace(
                    chant.GetProperty("text").GetString()!),
                NormalizeWhitespace(
                    string.Join(" ", lines)));

            Assert.True(
                chant.GetProperty("linesPerPage")
                    .GetInt32() > 0);

            _ = chant.GetProperty("openVocabulary")
                .GetBoolean();
        }
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void LocalizedIncantationsPermitRecognition(
        string spellId)
    {
        using var document =
            LoadDefinition(GetMetadata(spellId));

        var chants =
            document.RootElement.GetProperty("chants");

        foreach (var language in chants.EnumerateObject())
        {
            string speech = language.Value
                .GetProperty("text")
                .GetString()!;

            string[] tokens = Tokenize(speech);

            Assert.True(
                AscendantVerseRecognition.Allows(
                    spellId,
                    tokens),
                $"{spellId} failed recognition for " +
                $"{language.Name}: {speech}");
        }
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void OptionalRangeIsPositive(
        string spellId)
    {
        using var document =
            LoadDefinition(GetMetadata(spellId));

        var effect =
            document.RootElement.GetProperty("effect");

        if (effect.TryGetProperty(
            "maxRangeBlocks",
            out var range))
        {
            double value = range.GetDouble();

            Assert.True(double.IsFinite(value));
            Assert.True(value > 0);
        }
    }

    private static SpellMetadata GetMetadata(
        string spellId)
    {
        Assert.True(
            SpellMetadataCatalog.TryGet(
                spellId,
                out var metadata));

        Assert.NotNull(metadata);

        return metadata!;
    }

    private static JsonDocument LoadDefinition(
        SpellMetadata metadata)
    {
        string resourceName =
            ResourcePrefix +
            metadata.DefinitionName +
            ".json";

        using var stream = typeof(SpellDefinitionTests)
            .Assembly
            .GetManifestResourceStream(resourceName);

        Assert.NotNull(stream);

        return JsonDocument.Parse(stream!);
    }

    private static void AssertRequiredText(
        JsonElement element,
        string propertyName)
    {
        Assert.False(
            string.IsNullOrWhiteSpace(
                element.GetProperty(propertyName)
                    .GetString()),
            $"Missing or empty property: {propertyName}");
    }

    private static void AssertNonNegative(
        JsonElement element,
        string propertyName)
    {
        double value =
            element.GetProperty(propertyName).GetDouble();

        Assert.True(double.IsFinite(value));
        Assert.True(
            value >= 0,
            $"{propertyName} cannot be negative.");
    }

    private static string NormalizeWhitespace(
        string value)
    {
        return Regex.Replace(
            value.Trim(),
            @"\s+",
            " ");
    }

    private static string[] Tokenize(string speech)
    {
        return Regex.Matches(
                speech,
                @"[\p{L}\p{M}\p{N}'’]+")
            .Select(match => match.Value)
            .ToArray();
    }
}
