using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework.Travel;

internal sealed class SpellTravelValidator
{
    private const double CollisionSampleDistance = 0.05;
    private const double RangeTolerance = 0.001;

    private readonly ICoreServerAPI api;

    public SpellTravelValidator(ICoreServerAPI api)
    {
        ArgumentNullException.ThrowIfNull(api);

        this.api = api;
    }

    public bool IsCasterValid(IServerPlayer player)
    {
        if (player.ConnectionState != EnumClientState.Playing)
        {
            return false;
        }

        if (!ReferenceEquals(
            api.World.PlayerByUid(player.PlayerUID),
            player))
        {
            return false;
        }

        var entity = player.Entity;

        return entity is not null &&
               entity.Alive &&
               entity.Pos.Dimension == 0;
    }

    public Block? GetValidTarget(
        BlockPos target,
        int expectedBlockId)
    {
        if (target.dimension != 0)
        {
            return null;
        }

        IBlockAccessor accessor =
            api.World.BlockAccessor;

        if (accessor.GetChunkAtBlockPos(target) is null)
        {
            return null;
        }

        Block block = accessor.GetBlock(target);

        if (block.Id == 0 ||
            block.Id != expectedBlockId)
        {
            return null;
        }

        return block;
    }

    public bool IsPathClear(
        Vec3d from,
        Vec3d to,
        double maximumDistance,
        System.Func<BlockPos, Vec3d, bool> isSolid,
        string spellName)
    {
        ArgumentNullException.ThrowIfNull(isSolid);

        double distance = from.DistanceTo(to);

        if (!double.IsFinite(maximumDistance) ||
            maximumDistance <= 0 ||
            !double.IsFinite(distance) ||
            distance > maximumDistance + RangeTolerance)
        {
            return false;
        }

        int samples = Math.Max(
            1,
            (int)Math.Ceiling(
                distance / CollisionSampleDistance));

        IBlockAccessor accessor =
            api.World.BlockAccessor;

        for (int i = 0; i <= samples; i++)
        {
            double progress = (double)i / samples;

            var point = new Vec3d(
                from.X + (to.X - from.X) * progress,
                from.Y + (to.Y - from.Y) * progress,
                from.Z + (to.Z - from.Z) * progress);

            var position = new BlockPos(
                (int)Math.Floor(point.X),
                (int)Math.Floor(point.Y),
                (int)Math.Floor(point.Z),
                0);

            if (accessor.GetChunkAtBlockPos(position) is null)
            {
                api.Logger.Notification(
                    $"[Arcanum Ascendant] {spellName} path rejected: " +
                    $"unloaded chunk at {position}.");

                return false;
            }

            if (isSolid(position, point))
            {
                Block obstruction =
                    accessor.GetBlock(position);

                api.Logger.Notification(
                    $"[Arcanum Ascendant] {spellName} path rejected: " +
                    $"solid obstruction {obstruction.Code} " +
                    $"at {position}. " +
                    $"Sample: {point.X:F4}, " +
                    $"{point.Y:F4}, {point.Z:F4}. " +
                    $"Segment distance: {distance:F4}.");

                return false;
            }
        }

        return true;
    }
}