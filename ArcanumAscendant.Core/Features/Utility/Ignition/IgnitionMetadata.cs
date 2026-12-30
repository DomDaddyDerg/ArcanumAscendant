using ArcanumAscendant.Features.SpellFramework.Registration;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal static class IgnitionMetadata
{
    public const string SpellId =
        "ascendant_ignite";

    public const string EffectId =
        "ascendant_ignite";

    public const string DefinitionName =
        "ignite";

    public static SpellMetadata Definition { get; } =
        new(
            SpellId,
            EffectId,
            DefinitionName,

            new SpellRecognitionRules(
                new[]
                {
                    // English
                    "embers",
                    "flame",

                    // Russian
                    "угли",
                    "пламени",

                    // Ukrainian
                    "жарини",
                    "полум'я",
                    "полум’я"
                }));
}