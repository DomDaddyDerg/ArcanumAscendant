using System;
using ArcanumAscendant.Features.SpellFramework.Targeting;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework.Travel;

internal sealed class TravelingBlockSpellExecutor
{
    private const double FailureForwardOffset = 0.65;
    private const double FailureVerticalOffset = 0.30;

    private readonly ICoreServerAPI api;
    private readonly BlockSpellTargeting targeting;
    private readonly SpellTravelValidator validator;
    private readonly TravelingEffectController travelController;

    public TravelingBlockSpellExecutor(
        ICoreServerAPI api,
        TravelingEffectController travelController)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(travelController);

        this.api = api;
        this.travelController = travelController;

        targeting = new BlockSpellTargeting(api);
        validator = new SpellTravelValidator(api);
    }

    public void Execute(
        SpellExecutionContext context,
        ITravelingBlockSpell spell)
    {
        if (!validator.IsCasterValid(context.Player))
        {
            return;
        }

        float range = Math.Min(
            context.MaxRangeBlocks,
            spell.MaximumRange);

        if (!float.IsFinite(range) || range <= 0f)
        {
            return;
        }

        var (origin, direction) =
            BlockSpellTargeting.GetAim(context.Player);

        BlockSpellTarget? selection =
            targeting.FindBlock(
                origin,
                direction,
                range);

        if (selection is null)
        {
            RejectLaunch(context, spell, origin, direction);
            return;
        }

        BlockPos target = selection.Position;
        int expectedBlockId = selection.Block.Id;

        if (!IsTargetValid(
            context,
            spell,
            target,
            expectedBlockId))
        {
            RejectLaunch(context, spell, origin, direction);
            return;
        }

        if (!spell.IsTargetReady(
            context,
            selection.Block,
            target))
        {
            api.Logger.Notification(
                $"[Arcanum Ascendant] {spell.SpellName} " +
                $"launch rejected: target {selection.Block.Code} " +
                $"at {target} is not ready.");

            RejectLaunch(context, spell, origin, direction);
            return;
        }

        Vec3d? destination =
            BlockSpellTargeting.GetTravelDestination(
                origin,
                selection.HitPosition,
                range);

        if (destination is null)
        {
            RejectLaunch(context, spell, origin, direction);
            return;
        }

        if (!IsPathClear(
            context,
            spell,
            origin,
            destination))
        {
            RejectLaunch(context, spell, origin, direction);
            return;
        }

        var effect = new TravelingEffect(
            origin,
            destination,
            spell.TravelSpeed);

        int flightId = spell.Visuals.CreateFlightId();

        var velocity = new Vec3d(
            (destination.X - origin.X) / effect.Duration,
            (destination.Y - origin.Y) / effect.Duration,
            (destination.Z - origin.Z) / effect.Duration);

        bool started = travelController.TryStart(
            effect,

            (previous, proposed) =>
            {
                if (!validator.IsCasterValid(context.Player))
                {
                    api.Logger.Notification(
                        $"[Arcanum Ascendant] {spell.SpellName} " +
                        $"flight {flightId} rejected: caster invalid.");

                    return false;
                }

                if (!IsTargetValid(
                    context,
                    spell,
                    target,
                    expectedBlockId))
                {
                    api.Logger.Notification(
                        $"[Arcanum Ascendant] {spell.SpellName} " +
                        $"flight {flightId} rejected: " +
                        $"target invalid at {target}.");

                    return false;
                }

                if (!IsPathClear(
                    context,
                    spell,
                    previous,
                    proposed))
                {
                    api.Logger.Notification(
                        $"[Arcanum Ascendant] {spell.SpellName} " +
                        $"flight {flightId} rejected: " +
                        $"path obstructed at " +
                        $"{effect.Progress:P1} progress.");

                    return false;
                }

                return true;
            },

            arrived => CompleteEffect(
                context,
                spell,
                arrived,
                target,
                expectedBlockId,
                flightId),

            cancelled => CancelEffect(
                context,
                spell,
                cancelled,
                flightId));

        if (!started)
        {
            RejectLaunch(context, spell, origin, direction);
            return;
        }

        TryVisual(spell, () => spell.Visuals.Launch(
            context.NativeServer,
            context.Player,
            context.SessionId,
            context.Slot,
            flightId,
            origin,
            velocity,
            (float)effect.Duration));

        api.Logger.Notification(
            $"[Arcanum Ascendant] {spell.SpellName} launched " +
            $"by {context.Player.PlayerName}. " +
            $"Flight: {flightId}, " +
            $"Distance: {effect.Distance:F2}, " +
            $"Duration: {effect.Duration:F2}s.");
    }

    private bool IsTargetValid(
        SpellExecutionContext context,
        ITravelingBlockSpell spell,
        BlockPos target,
        int expectedBlockId)
    {
        var block = validator.GetValidTarget(
            target,
            expectedBlockId);

        return block is not null &&
               spell.IsTargetValid(
                   context,
                   block,
                   target);
    }

    private bool IsPathClear(
        SpellExecutionContext context,
        ITravelingBlockSpell spell,
        Vec3d from,
        Vec3d to)
    {
        return validator.IsPathClear(
            from,
            to,
            spell.MaximumRange,
            (position, point) => spell.IsSolid(
                context,
                position,
                point),
            spell.SpellName);
    }

    private void RejectLaunch(
        SpellExecutionContext context,
        ITravelingBlockSpell spell,
        Vec3d origin,
        Vec3d direction)
    {
        Vec3d position = origin.AddCopy(
            direction.X * FailureForwardOffset,
            direction.Y * FailureForwardOffset
                - FailureVerticalOffset,
            direction.Z * FailureForwardOffset);

        if (!double.IsFinite(position.X) ||
            !double.IsFinite(position.Y) ||
            !double.IsFinite(position.Z))
        {
            return;
        }

        if (!IsPathClear(
            context,
            spell,
            origin,
            position))
        {
            position = origin.Clone();
        }

        TryVisual(spell, () => spell.Visuals.Fail(
            context.NativeServer,
            context.Player,
            context.SessionId,
            context.Slot,
            position));
    }

    private void CompleteEffect(
        SpellExecutionContext context,
        ITravelingBlockSpell spell,
        TravelingEffect effect,
        BlockPos target,
        int expectedBlockId,
        int flightId)
    {
        bool accepted = false;

        try
        {
            if (!validator.IsCasterValid(context.Player))
            {
                api.Logger.Notification(
                    $"[Arcanum Ascendant] {spell.SpellName} " +
                    $"arrival {flightId} rejected: caster invalid.");

                return;
            }

            if (!IsTargetValid(
                context,
                spell,
                target,
                expectedBlockId))
            {
                api.Logger.Notification(
                    $"[Arcanum Ascendant] {spell.SpellName} " +
                    $"arrival {flightId} rejected: " +
                    $"target invalid at {target}.");

                return;
            }

            accepted = spell.ApplyEffect(
                context,
                target);

            if (!accepted)
            {
                api.Logger.Notification(
                    $"[Arcanum Ascendant] {spell.SpellName} " +
                    $"arrival {flightId} rejected: " +
                    $"interaction denied at {target}.");

                return;
            }

            spell.OnEffectApplied(
                context,
                target);

            api.Logger.Notification(
                $"[Arcanum Ascendant] {spell.SpellName} " +
                $"interaction accepted at {target} " +
                $"by {context.Player.PlayerName}. " +
                $"Flight: {flightId}.");
        }
        finally
        {
            if (accepted)
            {
                TryVisual(spell, () => spell.Visuals.Arrive(
                    context.NativeServer,
                    context.Player,
                    context.SessionId,
                    context.Slot,
                    flightId,
                    effect.Position));
            }
            else
            {
                CancelEffect(
                    context,
                    spell,
                    effect,
                    flightId);
            }
        }
    }

    private void CancelEffect(
        SpellExecutionContext context,
        ITravelingBlockSpell spell,
        TravelingEffect effect,
        int flightId)
    {
        TryVisual(spell, () => spell.Visuals.Cancel(
            context.NativeServer,
            context.Player,
            context.SessionId,
            context.Slot,
            flightId,
            effect.Position));

        api.Logger.Notification(
            $"[Arcanum Ascendant] {spell.SpellName} cancelled. " +
            $"Flight: {flightId}.");
    }

    private void TryVisual(
        ITravelingBlockSpell spell,
        Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            api.Logger.Error(
                $"[Arcanum Ascendant] {spell.SpellName} " +
                $"visual notification failed: {ex}");
        }
    }
}