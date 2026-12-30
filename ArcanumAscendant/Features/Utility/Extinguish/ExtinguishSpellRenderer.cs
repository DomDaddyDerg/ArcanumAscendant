
using System;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.Utility.Extinguish;

internal sealed class ExtinguishSpellRenderer
    : ITravelingSpellRenderer
{
    private const float WaterballRadius = 0.125f;

    private const float DropletsPerSecond = 8f;

    private readonly NativeWaterRenderer renderer;

    public ExtinguishSpellRenderer(
        NativeWaterRenderer renderer)
    {
        ArgumentNullException.ThrowIfNull(renderer);

        this.renderer = renderer;
    }

    public void PrepareLaunch(
        object nativeClient,
        long entityId)
    {
        renderer.ClearCasterCharge(
            nativeClient,
            entityId);
    }

    public object? GetStage(
        object nativeClient)
    {
        return renderer.GetStage(nativeClient);
    }

    public Action<TravelingSpellAnimationFrame>
        CreateFlightRenderer(
            object nativeClient,
            object stage)
    {
        float dropletAccumulator = 0f;

        return frame =>
        {
            RenderProjectile(stage, frame);

            if (!frame.IsTraveling)
            {
                return;
            }

            float deltaTime = frame.DeltaTime;

            if (!float.IsFinite(deltaTime) ||
                deltaTime <= 0f)
            {
                return;
            }

            dropletAccumulator +=
                Math.Min(deltaTime, 0.25f) *
                DropletsPerSecond;

            int count = Math.Min(
                3,
                (int)dropletAccumulator);

            if (count <= 0)
            {
                return;
            }

            dropletAccumulator -= count;

            RenderDroplets(
                stage,
                frame,
                count);
        };
    }

    private void RenderProjectile(
        object stage,
        TravelingSpellAnimationFrame frame)
    {
        float pulse =
            1f + 0.035f *
            MathF.Sin(frame.Elapsed * 9f);

        float stretch =
            1.08f + 0.035f *
            MathF.Sin(frame.Elapsed * 12f);

        double horizontalSpeed = Math.Sqrt(
            frame.Velocity.X * frame.Velocity.X +
            frame.Velocity.Z * frame.Velocity.Z);

        float yaw = (float)Math.Atan2(
            frame.Velocity.X,
            frame.Velocity.Z);

        float pitch = -(float)Math.Atan2(
            frame.Velocity.Y,
            horizontalSpeed);

        renderer.RenderWaterball(
            stage,
            frame.Position,
            WaterballRadius * pulse,
            stretch,
            yaw,
            pitch);
    }

    private void RenderDroplets(
        object stage,
        TravelingSpellAnimationFrame frame,
        int count)
    {
        renderer.EmitDroplets(
            stage,
            frame.Position,
            count,
            0.075f,
            new Vec3f(
                (float)(-frame.Velocity.X * 0.12),
                0.05f,
                (float)(-frame.Velocity.Z * 0.12)),
            spread: 0.12f,
            lifetime: 0.35f,
            size: 0.025f);
    }

    public void RenderArrival(
        object nativeClient,
        Vec3d position)
    {
        RenderImpact(
            nativeClient,
            position,
            successful: true);
    }

    public void RenderCancellation(
        object nativeClient,
        Vec3d position)
    {
        RenderImpact(
            nativeClient,
            position,
            successful: false);
    }

    public void RenderFailure(
        object nativeClient,
        Vec3d position)
    {
        RenderImpact(
            nativeClient,
            position,
            successful: false);
    }

    private void RenderImpact(
        object nativeClient,
        Vec3d position,
        bool successful)
    {
        object? stage =
            renderer.GetStage(nativeClient);

        if (stage is null)
        {
            return;
        }

        renderer.RenderSplash(
            stage,
            position,
            successful);
    }
}
