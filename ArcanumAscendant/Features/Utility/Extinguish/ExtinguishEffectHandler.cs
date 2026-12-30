
using ArcanumAscendant.Features.SpellFramework;
using ArcanumAscendant.Features.SpellFramework.Travel;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Utility.Extinguish;

internal sealed class ExtinguishEffectHandler
    : ISpellEffectHandler, ITravelingBlockSpell
{
    private readonly NativeExtinguishAdapter adapter;

    private readonly TravelingBlockSpellExecutor executor;

    public string EffectId =>
        ExtinguishMetadata.EffectId;

    public string SpellName => "Extinguish";

    public float MaximumRange => 8f;

    public float TravelSpeed => 2f;

    public ITravelingSpellVisuals Visuals { get; }

    public ExtinguishEffectHandler(
        ICoreServerAPI api,
        NativeExtinguishAdapter adapter,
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
        return adapter.IsSupportedTarget(
                   context.Player,
                   block,
                   position) &&
               adapter.CanUseTarget(
                   context.Player,
                   position);
    }

    public bool IsTargetReady(
        SpellExecutionContext context,
        Block block,
        BlockPos position)
    {
        return adapter.IsReadyToExtinguish(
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
        return adapter.TryExtinguish(
            context.Player,
            position);
    }

    public void OnEffectApplied(
        SpellExecutionContext context,
        BlockPos position)
    {
        // Native cooling methods already handle
        // their extinguishing sounds.
        //
        // Additional splash and steam effects
        // are handled by the client renderer.
    }
}
