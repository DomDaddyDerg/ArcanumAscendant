
using System;
using System.Reflection;
using ArcanumAscendant.Infrastructure.Reflection;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class NativeIgnitionAdapter
{


    private readonly MethodInfo kindlesMethod;
    private readonly MethodInfo hearthMethod;
    private readonly MethodInfo lightMethod;
    private readonly MethodInfo solidMethod;
    private readonly MethodInfo crackleMethod;

    public NativeIgnitionAdapter(Type serverType)
    {
        kindlesMethod = NativeReflection.RequireMethod(
            serverType,
            "Kindles",
            typeof(bool),
            false,
            typeof(Block));

        hearthMethod = NativeReflection.RequireMethod(
            serverType,
            "Hearth",
            typeof(bool),
            true,
            typeof(Block));

        lightMethod = NativeReflection.RequireMethod(
            serverType,
            "Light",
            typeof(bool),
            false,
            typeof(IServerPlayer),
            typeof(BlockPos));

        solidMethod = NativeReflection.RequireMethod(
            serverType,
            "Solid",
            typeof(bool),
            false,
            typeof(BlockPos),
            typeof(Vec3d));

        crackleMethod = NativeReflection.RequireMethod(
            serverType,
            "Crackle",
            typeof(void),
            false,
            typeof(BlockPos));
    }

    public bool IsIgnitable(
        object nativeServer,
        Block block)
    {
        return (bool)kindlesMethod.Invoke(
            nativeServer,
            new object[] { block })!;
    }

    public bool IsReadyToIgnite(
    IServerPlayer player,
    Block block,
    BlockPos position)
    {
        try
        {
            var entity = player.Entity;

            if (entity is null)
            {
                return false;
            }

            IIgnitable? ignitable =
                block.GetInterface<IIgnitable>(
                    entity.World,
                    position);

            if (ignitable is null)
            {
                return false;
            }

            EnumIgniteState state =
                ignitable.OnTryIgniteBlock(
                    entity,
                    position,
                    0f);

            return state == EnumIgniteState.Ignitable ||
                   state == EnumIgniteState.IgniteNow;
        }
        catch (Exception ex)
        {
            player.Entity?.World.Logger.Warning(
                $"[Arcanum Ascendant] Ignition readiness " +
                $"check failed at {position}: {ex}");

            return false;
        }
    }

    public bool IsHearth(Block block)
    {
        return (bool)hearthMethod.Invoke(
            null,
            new object[] { block })!;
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

    public bool TryIgnite(
        object nativeServer,
        IServerPlayer player,
        BlockPos position)
    {
        return (bool)lightMethod.Invoke(
            nativeServer,
            new object[] { player, position })!;
    }

    public void PlayIgnitionSound(
        object nativeServer,
        BlockPos position)
    {
        crackleMethod.Invoke(
            nativeServer,
            new object[] { position });
    }
}