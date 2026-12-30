using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework;

internal sealed record SpellExecutionContext(
    object NativeServer,
    IServerPlayer Player,
    string SpellId,
    string EffectId,
    int Slot,
    int SessionId,
    float Power,
    float MaxRangeBlocks
);