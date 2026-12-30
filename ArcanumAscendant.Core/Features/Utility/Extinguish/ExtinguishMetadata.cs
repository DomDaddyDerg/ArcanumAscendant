
using ArcanumAscendant.Features.SpellFramework.Registration;

namespace ArcanumAscendant.Features.Utility.Extinguish;

internal static class ExtinguishMetadata
{
    public const string SpellId =
        "ascendant_extinguish";

    public const string EffectId =
        "ascendant_extinguish";

    public const string DefinitionName =
        "extinguish";

    public static SpellMetadata Definition { get; } =
        new(
            SpellId,
            EffectId,
            DefinitionName,

            new SpellRecognitionRules(
                new[]
                {
                    // English
                    "silent",
                    "water",

                    // Russian
                    "утихни",
                    "воды",

                    // Ukrainian
                    "стихни",
                    "води"
                }));
}
