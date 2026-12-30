using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace ArcanumAscendant.Features.SpellFramework;

internal sealed class SpellEffectRegistry
{
    private readonly Dictionary<string, ISpellEffectHandler>
        handlers = new(StringComparer.Ordinal);

    public int Count => handlers.Count;

    public static bool IsCustomEffect(string? effectId)
    {
        return effectId?.StartsWith(
            "ascendant_",
            StringComparison.Ordinal) == true;
    }

    public void Register(ISpellEffectHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        string effectId = handler.EffectId;

        if (string.IsNullOrWhiteSpace(effectId) ||
            !IsCustomEffect(effectId) ||
            effectId.Length <= "ascendant_".Length)
        {
            throw new ArgumentException(
                $"Invalid Ascendant effect identifier: {effectId}",
                nameof(handler));
        }

        if (!handlers.TryAdd(effectId, handler))
        {
            throw new InvalidOperationException(
                $"Effect already registered: {effectId}");
        }
    }

    public bool Contains(string effectId)
    {
        return handlers.ContainsKey(effectId);
    }

    public bool TryGet(
        string effectId,
        [NotNullWhen(true)] out ISpellEffectHandler? handler)
    {
        return handlers.TryGetValue(effectId, out handler);
    }

    public void Clear()
    {
        handlers.Clear();
    }
}