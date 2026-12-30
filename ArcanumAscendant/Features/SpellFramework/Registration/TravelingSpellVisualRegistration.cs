using System;
using ArcanumAscendant.Features.SpellFramework.Visuals;

namespace ArcanumAscendant.Features.SpellFramework.Registration;

internal sealed record TravelingSpellVisualRegistration(
    TravelingSpellVisualEvents Events,
    Func<ITravelingSpellRenderer> CreateRenderer,
    TravelingSpellAnimationSettings? Settings = null);