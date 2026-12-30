using ArcanumAscendant.Features.SpellFramework.Visuals;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Travel;

internal interface ITravelingBlockSpell
{
    string SpellName { get; }

    float MaximumRange { get; }

    float TravelSpeed { get; }

    ITravelingSpellVisuals Visuals { get; }

    bool IsTargetValid(
        SpellExecutionContext context,
        Block block,
        BlockPos position);

    bool IsTargetReady(
        SpellExecutionContext context,
        Block block,
        BlockPos position);

    bool IsSolid(
        SpellExecutionContext context,
        BlockPos position,
        Vec3d point);

    bool ApplyEffect(
        SpellExecutionContext context,
        BlockPos position);

    void OnEffectApplied(
        SpellExecutionContext context,
        BlockPos position);
}