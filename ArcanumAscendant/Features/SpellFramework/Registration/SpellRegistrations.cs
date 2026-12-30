
using System;
using System.Collections.Generic;
using ArcanumAscendant.Features.Utility.Ignition;
using ArcanumAscendant.Features.Utility.Extinguish;

namespace ArcanumAscendant.Features.SpellFramework.Registration;

internal static class SpellRegistrations
{
    public static IReadOnlyList<SpellRegistration> All { get; } =
        CreateRegistrations();

    private static IReadOnlyList<SpellRegistration>
        CreateRegistrations()
    {
        var registrations = new[]
        {
            IgnitionRegistration.Create(),
            ExtinguishRegistration.Create()
        };

        Validate(registrations);

        ValidateMetadataConsistency(registrations);

        return Array.AsReadOnly(registrations);
    }

    private static void Validate(
        IEnumerable<SpellRegistration> registrations)
    {
        var spellIds = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var effectIds = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var definitionNames = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        var visualEvents = new HashSet<string>(
            StringComparer.Ordinal);

        foreach (var registration in registrations)
        {
            ValidateIdentifier(
                registration.SpellId,
                "spell");

            ValidateIdentifier(
                registration.EffectId,
                "effect");

            if (!spellIds.Add(registration.SpellId))
            {
                throw new InvalidOperationException(
                    $"Duplicate spell ID: " +
                    registration.SpellId);
            }

            if (!effectIds.Add(registration.EffectId))
            {
                throw new InvalidOperationException(
                    $"Duplicate effect ID: " +
                    registration.EffectId);
            }

            if (string.IsNullOrWhiteSpace(
                registration.DefinitionName))
            {
                throw new InvalidOperationException(
                    $"Missing definition name for " +
                    registration.SpellId);
            }

            if (!definitionNames.Add(
                registration.DefinitionName))
            {
                throw new InvalidOperationException(
                    $"Duplicate spell definition: " +
                    registration.DefinitionName);
            }

            ArgumentNullException.ThrowIfNull(
                registration.CreateServerHandler);

            if (registration.Visuals is not null)
            {
                ValidateVisualRegistration(
                    registration.Visuals,
                    visualEvents);
            }
        }
    }

    private static void ValidateIdentifier(
        string identifier,
        string kind)
    {
        if (string.IsNullOrWhiteSpace(identifier) ||
            !identifier.StartsWith(
                "ascendant_",
                StringComparison.Ordinal) ||
            identifier.Length <= "ascendant_".Length)
        {
            throw new InvalidOperationException(
                $"Invalid Ascendant {kind} ID: " +
                identifier);
        }
    }

    private static void ValidateVisualRegistration(
        TravelingSpellVisualRegistration registration,
        HashSet<string> knownEvents)
    {
        ArgumentNullException.ThrowIfNull(
            registration.Events);

        ArgumentNullException.ThrowIfNull(
            registration.CreateRenderer);

        string[] events =
        {
            registration.Events.Launch,
            registration.Events.Arrival,
            registration.Events.Cancel,
            registration.Events.Failure
        };

        foreach (string eventName in events)
        {
            ValidateIdentifier(
                eventName,
                "visual event");

            if (!knownEvents.Add(eventName))
            {
                throw new InvalidOperationException(
                    $"Duplicate visual event: {eventName}");
            }
        }
    }

    private static void ValidateMetadataConsistency(
        IReadOnlyList<SpellRegistration> registrations)
    {
        var metadataCatalog = SpellMetadataCatalog.All;

        if (registrations.Count != metadataCatalog.Count)
        {
            throw new InvalidOperationException(
                "Spell metadata and runtime registration " +
                "counts do not match.");
        }

        for (int i = 0; i < registrations.Count; i++)
        {
            SpellRegistration registration =
                registrations[i];

            SpellMetadata expectedMetadata =
                metadataCatalog[i];

            if (!ReferenceEquals(
                    registration.Metadata,
                    expectedMetadata))
            {
                throw new InvalidOperationException(
                    $"Spell metadata mismatch at index {i}. " +
                    $"Expected: {expectedMetadata.SpellId}, " +
                    $"actual: {registration.SpellId}.");
            }
        }
    }
}
