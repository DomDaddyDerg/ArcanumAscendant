
using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;
using Vintagestory.GameContent;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class NativeIgnitionAdapter
{
    private readonly Type serverType;

    private readonly MethodInfo kindlesMethod;
    private readonly MethodInfo hearthMethod;
    private readonly MethodInfo lightMethod;
    private readonly MethodInfo solidMethod;
    private readonly MethodInfo crackleMethod;

    public NativeIgnitionAdapter(Type serverType)
    {
        this.serverType = serverType;

        kindlesMethod = RequireMethod(
            "Kindles",
            typeof(bool),
            false,
            typeof(Block));

        hearthMethod = RequireMethod(
            "Hearth",
            typeof(bool),
            true,
            typeof(Block));

        lightMethod = RequireMethod(
            "Light",
            typeof(bool),
            false,
            typeof(IServerPlayer),
            typeof(BlockPos));

        solidMethod = RequireMethod(
            "Solid",
            typeof(bool),
            false,
            typeof(BlockPos),
            typeof(Vec3d));

        crackleMethod = RequireMethod(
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

    private MethodInfo RequireMethod(
        string name,
        Type returnType,
        bool isStatic,
        params Type[] parameterTypes)
    {
        MethodInfo method = AccessTools.Method(
            serverType,
            name,
            parameterTypes)
            ?? throw new MissingMethodException(
                serverType.FullName,
                name);

        if (method.ReturnType != returnType ||
            method.IsStatic != isStatic)
        {
            throw new InvalidOperationException(
                $"Unexpected native ignition method " +
                $"signature: {name}");
        }

        return method;
    }
}
