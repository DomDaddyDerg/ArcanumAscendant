
using System;
using System.Reflection;
using ArcanumAscendant.Infrastructure.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ArcanumAscendant.Features.Utility.Extinguish;

internal sealed class NativeExtinguishAdapter
{
    private const float TorchCoolingStrength = 1.6f;
    private const float FirepitCoolingStrength = 5f;
    private const float ForgeCoolingStrength = 30f;

    private readonly MethodInfo solidMethod;

    public NativeExtinguishAdapter(Type serverType)
    {
        solidMethod = NativeReflection.RequireMethod(
            serverType,
            "Solid",
            typeof(bool),
            false,
            typeof(BlockPos),
            typeof(Vec3d));
    }

    public bool IsSupportedTarget(
        IServerPlayer player,
        Block block,
        BlockPos position)
    {
        var world = player.Entity?.World;

        if (world is null || block.Id == 0)
        {
            return false;
        }

        var blockEntity =
            world.BlockAccessor.GetBlockEntity(position);

        return blockEntity switch
        {
            BlockEntityTorch => true,
            BlockEntityFirepit => true,
            BlockEntityForge => true,
            _ => false
        };
    }

    public bool CanUseTarget(
        IServerPlayer player,
        BlockPos position)
    {
        var world = player.Entity?.World;

        if (world is null)
        {
            return false;
        }

        return player.HasPrivilege(Privilege.useblock) &&
               world.Claims.TryAccess(
                   player,
                   position,
                   EnumBlockAccessFlags.Use);
    }

    public bool IsReadyToExtinguish(
        IServerPlayer player,
        Block block,
        BlockPos position)
    {
        var world = player.Entity?.World;

        if (world is null ||
            !CanUseTarget(player, position))
        {
            return false;
        }

        var blockEntity =
            world.BlockAccessor.GetBlockEntity(position);

        return blockEntity switch
        {
            BlockEntityTorch =>
                IsLitTorch(block),

            BlockEntityFirepit firepit =>
                firepit.IsBurning ||
                firepit.IsSmoldering,

            BlockEntityForge forge =>
                forge.IsBurning,

            _ => false
        };
    }

    public bool IsSolid(
        object nativeServer,
        BlockPos position,
        Vec3d point)
    {
        return (bool)solidMethod.Invoke(
            nativeServer,
            new object[] { position, point })!;
    }

    public bool TryExtinguish(
        IServerPlayer player,
        BlockPos position)
    {
        var world = player.Entity?.World;

        if (world is null)
        {
            return false;
        }

        var accessor = world.BlockAccessor;

        try
        {
            var block = accessor.GetBlock(position);

            if (!IsSupportedTarget(
                    player,
                    block,
                    position) ||
                !IsReadyToExtinguish(
                    player,
                    block,
                    position))
            {
                return false;
            }

            var blockEntity =
                accessor.GetBlockEntity(position);

            switch (blockEntity)
            {
                case BlockEntityTorch torch:

                    torch.CoolNow(
                        TorchCoolingStrength,
                        (_, _, _, _) => { });

                    return IsExtinguishedTorch(
                        accessor.GetBlock(position));

                case BlockEntityFirepit firepit:

                    firepit.CoolNow(
                        FirepitCoolingStrength,
                        (_, _, _, _) => { });

                    return !firepit.IsBurning &&
                           !firepit.IsSmoldering;

                case BlockEntityForge forge:

                    forge.CoolNow(
                        ForgeCoolingStrength,
                        (_, _, _, _) => { });

                    return !forge.IsBurning;

                default:
                    return false;
            }
        }
        catch (Exception ex)
        {
            world.Logger.Warning(
                $"[Arcanum Ascendant] Extinguish failed " +
                $"at {position}: {ex}");

            return false;
        }
    }

    private static bool IsLitTorch(Block block)
    {
        return block.Variant.TryGetValue(
                   "state",
                   out var state) &&
               string.Equals(
                   state,
                   "lit",
                   StringComparison.Ordinal);
    }

    private static bool IsExtinguishedTorch(Block block)
    {
        return block.Variant.TryGetValue(
                   "state",
                   out var state) &&
               string.Equals(
                   state,
                   "extinct",
                   StringComparison.Ordinal);
    }
}
