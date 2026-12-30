using ArcanumAscendant.Features.SpellFramework;
using ArcanumAscendant.Features.SpellFramework.Travel;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class IgnitionEffectHandler
    : ISpellEffectHandler, ITravelingBlockSpell
{
    private readonly NativeIgnitionAdapter adapter;
    private readonly TravelingBlockSpellExecutor executor;

    public string EffectId => IgnitionMetadata.EffectId;

    public string SpellName => "Ignition";

    public float MaximumRange => 8f;

    public float TravelSpeed => 2f;

    public ITravelingSpellVisuals Visuals { get; }

    public IgnitionEffectHandler(
        ICoreServerAPI api,
        NativeIgnitionAdapter adapter,
        ITravelingSpellVisuals visuals,
        TravelingEffectController travelController)
    {
        this.adapter = adapter;

        Visuals = visuals;

        executor = new TravelingBlockSpellExecutor(
            api,
            travelController);
    }

    public void Execute(SpellExecutionContext context)
    {
        executor.Execute(context, this);
    }

    public bool IsTargetValid(
        SpellExecutionContext context,
        Block block,
        BlockPos position)
    {
        return adapter.IsHearth(block) &&
               adapter.IsIgnitable(
                   context.NativeServer,
                   block);
    }

    public bool IsTargetReady(
        SpellExecutionContext context,
        Block block,
        BlockPos position)
    {
        return adapter.IsReadyToIgnite(
            context.Player,
            block,
            position);
    }

    public bool IsSolid(
        SpellExecutionContext context,
        BlockPos position,
        Vec3d point)
    {
        return adapter.IsSolid(
            context.NativeServer,
            position,
            point);
    }

    public bool ApplyEffect(
        SpellExecutionContext context,
        BlockPos position)
    {
        return adapter.TryIgnite(
            context.NativeServer,
            context.Player,
            position);
    }

    public void OnEffectApplied(
        SpellExecutionContext context,
        BlockPos position)
    {
        adapter.PlayIgnitionSound(
            context.NativeServer,
            position);
    }
}