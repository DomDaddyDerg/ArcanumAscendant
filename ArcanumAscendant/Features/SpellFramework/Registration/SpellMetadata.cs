namespace ArcanumAscendant.Features.SpellFramework.Registration;

internal sealed record SpellMetadata(
    string SpellId,
    string EffectId,
    string DefinitionName,
    SpellRecognitionRules Recognition);