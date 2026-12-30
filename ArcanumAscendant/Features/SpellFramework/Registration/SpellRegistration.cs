using System;
using ArcanumAscendant.Features.SpellFramework.Travel;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework.Registration;

internal sealed record SpellRegistration(
    SpellMetadata Metadata,
    Func<
        ICoreServerAPI,
        Type,
        TravelingEffectController,
        ISpellEffectHandler> CreateServerHandler,
    TravelingSpellVisualRegistration? Visuals = null)
{
    public string SpellId => Metadata.SpellId;

    public string EffectId => Metadata.EffectId;

    public string DefinitionName => Metadata.DefinitionName;
}