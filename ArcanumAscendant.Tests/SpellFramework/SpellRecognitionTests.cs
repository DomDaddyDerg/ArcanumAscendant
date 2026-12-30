using ArcanumAscendant.Features.Spellcraft;
using ArcanumAscendant.Features.SpellFramework.Registration;
using System.Collections.Generic;
using System.Linq;
using System;
using Xunit;

namespace ArcanumAscendant.Tests;

public sealed class SpellRecognitionTests
{
    private const string Ignition = "ascendant_ignite";
    private const string Extinguish = "ascendant_extinguish";

    private const string FortressIncantation =
        "primordial earth ancient stone beneath my feet " +
        "heed my call with indomitable strength and the " +
        "weight of the mountain build a small castle " +
        "upon me five paces outward eight paces high " +
        "wall thickness of three let it rise with " +
        "unshakable power so be it";

    public static IEnumerable<object[]> RegisteredSpells =>
        SpellMetadataCatalog.All.Select(
            metadata => new object[] { metadata.SpellId });

    public static TheoryData<string, string>
        AcceptedSpeech => new()
        {
            // Ignition
            { Ignition, "sleeping embers" },
            { Ignition, "sleeping EMBERS" },
            { Ignition, "awaken with the breath of flame" },
            { Ignition, "спящие угли" },
            { Ignition, "пламени" },
            { Ignition, "сплячі жарини" },
            { Ignition, "полум'я" },
            { Ignition, "полум’я" },

            // Extinguish
            { Extinguish, "silent" },
            { Extinguish, "water" },
            { Extinguish, "утихни" },
            { Extinguish, "воды" },
            { Extinguish, "стихни" },
            { Extinguish, "води" }
        };

    public static TheoryData<string, string>
        RejectedSpeech => new()
        {
            // Ignition
            { Ignition, "primordial earth" },
            { Ignition, "heed my call" },
            { Ignition, "heed my call with" },
            { Ignition, "with indomitable strength" },
            { Ignition, "build a small castle upon me" },
            { Ignition, "five paces outward" },
            { Ignition, "eight paces high" },
            { Ignition, "wall thickness of three" },
            { Ignition, "sleeping" },
            { Ignition, "awaken with the breath of" },

            // Extinguish
            { Extinguish, "stone" },
            { Extinguish, "fortress" },
            { Extinguish, "embers" },
            { Extinguish, "flame" },
            { Extinguish, "flames" }
        };

    public static TheoryData<string, string>
        CompleteIncantations => new()
        {
            {
                Ignition,
                "sleeping embers heed my call " +
                "awaken with the breath of flame"
            },
            {
                Extinguish,
                "restless flames heed my call " +
                "fall silent beneath the breath of water"
            }
        };

    [Theory]
    [InlineData("earth_fortress")]
    [InlineData("fireball")]
    [InlineData("own:test")]
    public void NonAscendantSpellsRemainEligible(
        string spellId)
    {
        Assert.True(
            AscendantVerseRecognition.Allows(
                spellId,
                Array.Empty<string>()));
    }

    [Theory]
    [MemberData(nameof(AcceptedSpeech))]
    public void DistinctiveAnchorsPermitRecognition(
        string spellId,
        string speech)
    {
        Assert.True(
            AscendantVerseRecognition.Allows(
                spellId,
                Tokenize(speech)));
    }

    [Theory]
    [MemberData(nameof(AcceptedSpeech))]
    public void RecognitionIsCaseInsensitive(
        string spellId,
        string speech)
    {
        Assert.True(
            AscendantVerseRecognition.Allows(
                spellId,
                Tokenize(speech.ToUpperInvariant())));

        Assert.True(
            AscendantVerseRecognition.Allows(
                spellId,
                Tokenize(speech.ToLowerInvariant())));
    }

    [Theory]
    [MemberData(nameof(RejectedSpeech))]
    public void UnrelatedSpeechIsRejected(
        string spellId,
        string speech)
    {
        Assert.False(
            AscendantVerseRecognition.Allows(
                spellId,
                Tokenize(speech)));
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void RegisteredSpellsRejectEmptySpeech(string spellId)
    {
        Assert.False(
            AscendantVerseRecognition.Allows(
                spellId,
                Array.Empty<string>()));
    }

    [Theory]
    [MemberData(nameof(CompleteIncantations))]
    public void CompleteIncantationIsRecognized(
        string spellId,
        string speech)
    {
        Assert.True(
            AscendantVerseRecognition.Allows(
                spellId,
                Tokenize(speech)));
    }

    [Theory]
    [MemberData(nameof(RegisteredSpells))]
    public void EveryFortressSpeechPrefixIsRejected(
        string spellId)
    {
        string[] speech = Tokenize(FortressIncantation);

        for (int length = 0;
             length <= speech.Length;
             length++)
        {
            Assert.False(
                AscendantVerseRecognition.Allows(
                    spellId,
                    speech[..length]),
                $"{spellId} accepted fortress speech " +
                $"at prefix length {length}.");
        }
    }

    [Fact]
    public void IgnitionAndExtinguishRemainDistinct()
    {
        foreach (var row in CompleteIncantations)
        {
            string ownerId = (string)row[0];
            string speech = (string)row[1];

            string otherId = ownerId == Ignition
                ? Extinguish
                : Ignition;

            Assert.False(
                AscendantVerseRecognition.Allows(
                    otherId,
                    Tokenize(speech)));
        }
    }

    [Fact]
    public void UnknownAscendantSpellRejectsVerseMatching()
    {
        Assert.False(
            AscendantVerseRecognition.Allows(
                "ascendant_future_spell",
                new[] { "embers", "flame" }));
    }

    [Fact]
    public void EveryRegisteredSpellHasRecognitionTestData()
    {
        var acceptedIds = AcceptedSpeech
            .Select(row => (string)row[0])
            .ToHashSet(StringComparer.Ordinal);

        var rejectedIds = RejectedSpeech
            .Select(row => (string)row[0])
            .ToHashSet(StringComparer.Ordinal);

        var incantationIds = CompleteIncantations
            .Select(row => (string)row[0])
            .ToHashSet(StringComparer.Ordinal);

        foreach (var metadata in SpellMetadataCatalog.All)
        {
            Assert.Contains(metadata.SpellId, acceptedIds);
            Assert.Contains(metadata.SpellId, rejectedIds);
            Assert.Contains(metadata.SpellId, incantationIds);
        }
    }

    private static string[] Tokenize(string speech)
    {
        return speech.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);
    }

    [Fact]
    public void NullAnchorsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(
            () => new SpellRecognitionRules(null!));
    }

    [Fact]
    public void EmptyAnchorCollectionIsRejected()
    {
        Assert.Throws<ArgumentException>(
            () => new SpellRecognitionRules(
                Array.Empty<string>()));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    [InlineData("multiple words")]
    [InlineData("multiple\twords")]
    public void InvalidAnchorsAreRejected(string anchor)
    {
        Assert.Throws<ArgumentException>(
            () => new SpellRecognitionRules(
                new[] { anchor }));
    }

    [Fact]
    public void NullSpeechIsRejected()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.Throws<ArgumentNullException>(
            () => rules.Allows(null!));
    }

    [Fact]
    public void RecognitionRulesRejectEmptySpeech()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.False(
            rules.Allows(Array.Empty<string>()));
    }

    [Theory]
    [InlineData("ember")]
    [InlineData("EMBER")]
    [InlineData("Ember")]
    public void AnchorMatchingIgnoresCase(string word)
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.True(
            rules.Allows(new[] { word }));
    }

    [Theory]
    [InlineData("embers")]
    [InlineData("remember")]
    [InlineData("emberlight")]
    [InlineData("ember,")]
    public void PartialWordsDoNotMatch(string word)
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember" });

        Assert.False(
            rules.Allows(new[] { word }));
    }

    [Fact]
    public void AnyRegisteredAnchorPermitsRecognition()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember", "flame" });

        Assert.True(
            rules.Allows(
                new[] { "awaken", "flame" }));
    }

    [Fact]
    public void UnrelatedWordsDoNotPermitRecognition()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember", "flame" });

        Assert.False(
            rules.Allows(
                new[] { "ancient", "earth", "rise" }));
    }

    [Fact]
    public void DuplicateAnchorsAreHarmless()
    {
        var rules = new SpellRecognitionRules(
            new[] { "ember", "EMBER", "ember" });

        Assert.True(
            rules.Allows(new[] { "ember" }));
    }

    [Fact]
    public void SourceCollectionChangesDoNotAlterRules()
    {
        string[] anchors = { "ember" };

        var rules =
            new SpellRecognitionRules(anchors);

        anchors[0] = "water";

        Assert.True(
            rules.Allows(new[] { "ember" }));

        Assert.False(
            rules.Allows(new[] { "water" }));
    }

    [Fact]
    public void DifferentRulesRemainIndependent()
    {
        var fireRules = new SpellRecognitionRules(
            new[] { "ember" });

        var waterRules = new SpellRecognitionRules(
            new[] { "torrent" });

        Assert.True(
            fireRules.Allows(new[] { "ember" }));

        Assert.False(
            waterRules.Allows(new[] { "ember" }));

        Assert.True(
            waterRules.Allows(new[] { "torrent" }));

        Assert.False(
            fireRules.Allows(new[] { "torrent" }));
    }
}
