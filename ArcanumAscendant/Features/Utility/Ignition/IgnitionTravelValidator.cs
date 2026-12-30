
using System;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class IgnitionTravelValidator
{
    private const double CollisionSampleDistance = 0.05;

    private readonly ICoreServerAPI api;
    private readonly NativeIgnitionAdapter adapter;

    public IgnitionTravelValidator(
        ICoreServerAPI api,
        NativeIgnitionAdapter adapter)
    {
        this.api = api;
        this.adapter = adapter;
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

    public bool IsTargetValid(
        object nativeServer,
        BlockPos target,
        int expectedBlockId)
    {
        if (target.dimension != 0)
        {
            return false;
        }

        IBlockAccessor accessor =
            api.World.BlockAccessor;

        if (accessor.GetChunkAtBlockPos(target) is null)
        {
            return false;
        }

        Block block = accessor.GetBlock(target);

        return block.Id != 0 &&
               block.Id == expectedBlockId &&
               adapter.IsHearth(block) &&
               adapter.IsIgnitable(nativeServer, block);
    }

    public bool IsPathClear(
        object nativeServer,
        Vec3d from,
        Vec3d to)
    {
        double distance = from.DistanceTo(to);

        if (!double.IsFinite(distance) ||
            distance > 8.001)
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
                    $"[Arcanum Ascendant] Ignition path rejected: " +
                    $"unloaded chunk at {position}.");

                return false;
            }

            if (adapter.IsSolid(
                nativeServer,
                position,
                point))
            {
                Block obstruction = accessor.GetBlock(position);

                api.Logger.Notification(
                    $"[Arcanum Ascendant] Ignition path rejected: " +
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
