using System;
using ArcanumAscendant.Features.SpellFramework;
using ArcanumAscendant.Features.SpellFramework.Travel;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class IgnitionEffectHandler : ISpellEffectHandler
{
    private const float MaximumRange = 8f;
    private const float TravelSpeed = 2f;

    private const double SurfaceClearance = 0.025;
    private const double MinimumTravelDistance = 0.005;

    private readonly ICoreServerAPI api;
    private readonly NativeIgnitionAdapter adapter;
    private readonly NativeIgnitionVisualAdapter visuals;
    private readonly IgnitionTravelValidator validator;
    private readonly TravelingEffectController travelController;
    private const double FailureForwardOffset = 0.65;
    private const double FailureVerticalOffset = 0.30;
    public string EffectId => "ascendant_ignite";

    public IgnitionEffectHandler(
        ICoreServerAPI api,
        NativeIgnitionAdapter adapter,
        NativeIgnitionVisualAdapter visuals,
        TravelingEffectController travelController)
    {
        this.api = api;
        this.adapter = adapter;
        this.visuals = visuals;
        this.travelController = travelController;

        validator = new IgnitionTravelValidator(
            api,
            adapter);
    }


    public void Execute(SpellExecutionContext context)
    {
        if (!validator.IsCasterValid(context.Player))
        {
            return;
        }

        var entity = context.Player.Entity;

        float range = Math.Min(
            context.MaxRangeBlocks,
            MaximumRange);

        if (!float.IsFinite(range) || range <= 0f)
        {
            return;
        }

        Vec3d origin = entity.Pos.XYZ
            .Add(entity.LocalEyePos);

        Vec3d direction = entity.Pos
            .GetViewVector()
            .ToVec3d()
            .Normalize();

        Vec3d rayEnd = origin.AddCopy(
            direction.X * range,
            direction.Y * range,
            direction.Z * range);

        BlockSelection? blockSelection = null;
        EntitySelection? entitySelection = null;

        api.World.RayTraceForSelection(
            origin,
            rayEnd,
            ref blockSelection,
            ref entitySelection);

        if (blockSelection is null ||
            entitySelection is not null)
        {
            RejectLaunch(context, origin, direction);
            return;
        }

        BlockPos target = blockSelection.Position.Copy();

        if (target.dimension != 0)
        {
            RejectLaunch(context, origin, direction);
            return;
        }

        IBlockAccessor accessor =
            api.World.BlockAccessor;

        if (accessor.GetChunkAtBlockPos(target) is null)
        {
            RejectLaunch(context, origin, direction);
            return;
        }

        Block block = accessor.GetBlock(target);

        int expectedBlockId = block.Id;

        if (!validator.IsTargetValid(
            context.NativeServer,
            target,
            expectedBlockId))
        {
            RejectLaunch(context, origin, direction);
            return;
        }

        // Check ignition readiness before launching.
        if (!adapter.IsReadyToIgnite(
            context.Player,
            block,
            target))
        {
            api.Logger.Notification(
                $"[Arcanum Ascendant] Ignition launch rejected: " +
                $"target {block.Code} at {target} " +
                $"is not ready to ignite.");

            RejectLaunch(context, origin, direction);
            return;
        }

        Vec3d hit = blockSelection.FullPosition;

        double distance = origin.DistanceTo(hit);

        if (!double.IsFinite(distance) ||
            distance > range + 0.001 ||
            distance <= MinimumTravelDistance)
        {
            RejectLaunch(context, origin, direction);
            return;
        }

        // Stop just before the selected surface so
        // the intended target is not treated as a wall.
        double clearance = Math.Min(
            SurfaceClearance,
            distance * 0.25);

        double ratio =
            (distance - clearance) / distance;

        var destination = new Vec3d(
            origin.X + (hit.X - origin.X) * ratio,
            origin.Y + (hit.Y - origin.Y) * ratio,
            origin.Z + (hit.Z - origin.Z) * ratio);

        if (!validator.IsPathClear(
            context.NativeServer,
            origin,
            destination))
        {
            RejectLaunch(context, origin, direction);
            return;
        }

        var effect = new TravelingEffect(
            origin,
            destination,
            TravelSpeed);

        int flightId = visuals.CreateFlightId();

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
                        $"[Arcanum Ascendant] Ignition flight " +
                        $"{flightId} rejected: caster invalid.");

                    return false;
                }

                if (!validator.IsTargetValid(
                    context.NativeServer,
                    target,
                    expectedBlockId))
                {
                    api.Logger.Notification(
                        $"[Arcanum Ascendant] Ignition flight " +
                        $"{flightId} rejected: target invalid " +
                        $"at {target}.");

                    return false;
                }

                if (!validator.IsPathClear(
                    context.NativeServer,
                    previous,
                    proposed))
                {
                    api.Logger.Notification(
                        $"[Arcanum Ascendant] Ignition flight " +
                        $"{flightId} rejected: path obstructed " +
                        $"at {effect.Progress:P1} progress.");

                    return false;
                }

                return true;
            },

            arrived => CompleteIgnition(
                context,
                arrived,
                target,
                expectedBlockId,
                flightId),

            cancelled => CancelIgnition(
                context,
                cancelled,
                flightId));

        if (!started)
        {
            RejectLaunch(context, origin, direction);
            return;
        }

        TryVisual(() => visuals.Launch(
            context.NativeServer,
            context.Player,
            context.SessionId,
            context.Slot,
            flightId,
            origin,
            velocity,
            (float)effect.Duration));

        api.Logger.Notification(
            $"[Arcanum Ascendant] Ignition launched " +
            $"by {context.Player.PlayerName}. " +
            $"Flight: {flightId}, " +
            $"Distance: {effect.Distance:F2}, " +
            $"Duration: {effect.Duration:F2}s.");
    }

    private void RejectLaunch(
    SpellExecutionContext context,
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

        // Keep the failure effect on the caster's side
        // of nearby walls or other obstructions.
        if (!validator.IsPathClear(
            context.NativeServer,
            origin,
            position))
        {
            position = origin.Clone();
        }

        TryVisual(() => visuals.Fail(
            context.NativeServer,
            context.Player,
            context.SessionId,
            context.Slot,
            position));
    }
    private void CompleteIgnition(
        SpellExecutionContext context,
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
                    $"[Arcanum Ascendant] Ignition arrival " +
                    $"{flightId} rejected: caster invalid.");

                return;
            }

            if (!validator.IsTargetValid(
                context.NativeServer,
                target,
                expectedBlockId))
            {
                api.Logger.Notification(
                    $"[Arcanum Ascendant] Ignition arrival " +
                    $"{flightId} rejected: target invalid " +
                    $"at {target}.");

                return;
            }

            accepted = adapter.TryIgnite(
                context.NativeServer,
                context.Player,
                target);

            if (!accepted)
            {
                api.Logger.Notification(
                    $"[Arcanum Ascendant] Ignition arrival " +
                    $"{flightId} rejected: native ignition " +
                    $"interaction denied at {target}.");

                return;
            }

            adapter.PlayIgnitionSound(
                context.NativeServer,
                target);

            api.Logger.Notification(
                $"[Arcanum Ascendant] Ignition interaction " +
                $"accepted at {target} " +
                $"by {context.Player.PlayerName}. " +
                $"Flight: {flightId}.");
        }
        finally
        {
            if (accepted)
            {
                TryVisual(() => visuals.Arrive(
                    context.NativeServer,
                    context.Player,
                    context.SessionId,
                    context.Slot,
                    flightId,
                    effect.Position));
            }
            else
            {
                CancelIgnition(
                    context,
                    effect,
                    flightId);
            }
        }
    }

    private void CancelIgnition(
        SpellExecutionContext context,
        TravelingEffect effect,
        int flightId)
    {
        TryVisual(() => visuals.Cancel(
            context.NativeServer,
            context.Player,
            context.SessionId,
            context.Slot,
            flightId,
            effect.Position));

        api.Logger.Notification(
            $"[Arcanum Ascendant] Ignition cancelled. " +
            $"Flight: {flightId}.");
    }

    private void TryVisual(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            api.Logger.Error(
                $"[Arcanum Ascendant] Ignition visual " +
                $"notification failed: {ex}");
        }
    }
}