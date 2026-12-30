using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework.Targeting;

internal sealed record BlockSpellTarget(
    BlockPos Position,
    Block Block,
    Vec3d HitPosition);

internal sealed class BlockSpellTargeting
{
    private const double SurfaceClearance = 0.025;
    private const double MinimumTravelDistance = 0.005;
    private const double RangeTolerance = 0.001;

    private readonly ICoreServerAPI api;

    public BlockSpellTargeting(ICoreServerAPI api)
    {
        ArgumentNullException.ThrowIfNull(api);

        this.api = api;
    }

    public static (Vec3d Origin, Vec3d Direction)
        GetAim(IServerPlayer player)
    {
        var entity = player.Entity;

        Vec3d origin = entity.Pos.XYZ
            .Add(entity.LocalEyePos);

        Vec3d direction = entity.Pos
            .GetViewVector()
            .ToVec3d()
            .Normalize();

        return (origin, direction);
    }

    public BlockSpellTarget? FindBlock(
        Vec3d origin,
        Vec3d direction,
        float range)
    {
        if (!float.IsFinite(range) || range <= 0f)
        {
            return null;
        }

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
            return null;
        }

        BlockPos position =
            blockSelection.Position.Copy();

        if (position.dimension != 0)
        {
            return null;
        }

        IBlockAccessor accessor =
            api.World.BlockAccessor;

        if (accessor.GetChunkAtBlockPos(position) is null)
        {
            return null;
        }

        Block block = accessor.GetBlock(position);

        return new BlockSpellTarget(
            position,
            block,
            blockSelection.FullPosition);
    }

    public static Vec3d? GetTravelDestination(
        Vec3d origin,
        Vec3d hit,
        float range)
    {
        double distance = origin.DistanceTo(hit);

        if (!float.IsFinite(range) ||
            range <= 0f ||
            !double.IsFinite(distance) ||
            distance > range + RangeTolerance ||
            distance <= MinimumTravelDistance)
        {
            return null;
        }

        // Stop just before the selected surface.
        double clearance = Math.Min(
            SurfaceClearance,
            distance * 0.25);

        double ratio =
            (distance - clearance) / distance;

        return new Vec3d(
            origin.X + (hit.X - origin.X) * ratio,
            origin.Y + (hit.Y - origin.Y) * ratio,
            origin.Z + (hit.Z - origin.Z) * ratio);
    }
}