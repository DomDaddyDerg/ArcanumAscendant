using System;
using System.Collections.Generic;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class IgnitionSpellRenderer
    : ITravelingSpellRenderer
{
    private const float FlameWidth = 0.22f;
    private const float FlameHeight = 0.28f;

    private const float TrailWidth = 0.08f;
    private const float TrailDuration = 0.25f;
    private const int TrailPointCount = 12;

    private const float EmbersPerSecond = 12f;

    private readonly NativeFlameRenderer renderer;

    public IgnitionSpellRenderer(
        NativeFlameRenderer renderer)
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

    public Action<TravelingSpellAnimationFrame> CreateFlightRenderer(
        object nativeClient,
        object stage)
    {
        var trail = new List<Vec3d>(TrailPointCount);

        return frame =>
        {
            RenderProjectile(stage, frame);

            RenderTrail(
                stage,
                frame,
                trail);

            RenderEmbers(stage, frame);
        };
    }

    private void RenderProjectile(
        object stage,
        TravelingSpellAnimationFrame frame)
    {
        float pulse =
            1f + 0.025f *
            MathF.Sin(frame.Elapsed * 8f);

        renderer.RenderFlameTongue(
            stage,
            frame.Position,
            FlameWidth * pulse,
            FlameHeight * pulse);
    }

    private void RenderTrail(
        object stage,
        TravelingSpellAnimationFrame frame,
        List<Vec3d> trail)
    {
        trail.Clear();

        float trailAge = Math.Min(
            frame.Elapsed,
            TrailDuration);

        if (trailAge <= 0.001f)
        {
            return;
        }

        for (int i = 0; i < TrailPointCount; i++)
        {
            float fraction =
                i / (float)(TrailPointCount - 1);

            float sampleTime =
                frame.Elapsed - trailAge * fraction;

            trail.Add(
                frame.GetPositionAt(sampleTime));
        }

        renderer.RenderFlameRibbon(
            stage,
            trail,
            TrailWidth);
    }

    private void RenderEmbers(
        object stage,
        TravelingSpellAnimationFrame frame)
    {
        if (!frame.IsTraveling)
        {
            return;
        }

        renderer.EmitEmbers(
            stage,
            frame.Position,
            frame.DeltaTime * EmbersPerSecond,
            0.10f,
            new Vec3f(
                (float)(-frame.Velocity.X * 0.08),
                0.20f,
                (float)(-frame.Velocity.Z * 0.08)),
            spread: 0.18f,
            lifetime: 0.9f,
            gravity: -0.05f,
            size: 0.06f);
    }

    public void RenderArrival(
        object nativeClient,
        Vec3d position)
    {
        object? stage =
            renderer.GetStage(nativeClient);

        if (stage is null)
        {
            return;
        }

        renderer.EmitFire(
            stage,
            position,
            12,
            0.12f,
            new Vec3f(0f, 0.65f, 0f),
            0.4f,
            0.4f,
            0.085f);
    }

    public void RenderCancellation(
        object nativeClient,
        Vec3d position)
    {
        RenderDissipation(
            nativeClient,
            position);
    }

    public void RenderFailure(
        object nativeClient,
        Vec3d position)
    {
        RenderDissipation(
            nativeClient,
            position);
    }

    private void RenderDissipation(
        object nativeClient,
        Vec3d position)
    {
        renderer.RenderDissipation(
            nativeClient,
            position,
            "fire");
    }
}