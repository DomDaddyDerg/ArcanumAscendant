using System;
using System.Collections.Generic;
using ArcanumAscendant.Features.SpellFramework.Visuals;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class IgnitionAnimationController : IDisposable
{
    private const int MaximumActiveFlights = 128;
    private const float MaximumDuration = 4.5f;
    private const float ConfirmationGracePeriod = 0.5f;
    private const float FlameWidth = 0.22f;
    private const float FlameHeight = 0.28f;

    private const float TrailWidth = 0.08f;
    private const float TrailDuration = 0.25f;
    private const int TrailPointCount = 12;
    private const float EmbersPerSecond = 12f;
    private readonly NativeFlameRenderer renderer;
    private readonly NativeAnimationAdapter animations;

    private readonly Dictionary<
        (long Entity, int Flight),
        NativeAnimationActor> activeFlights = new();

    private bool disposed;

    public IgnitionAnimationController(
        NativeFlameRenderer renderer,
        NativeAnimationAdapter animations)
    {
        this.renderer = renderer;
        this.animations = animations;
    }

    public void Launch(
        object nativeClient,
        long entityId,
        int flightId,
        Vec3d origin,
        Vec3d velocity,
        float duration)
    {
        if (disposed ||
            !IsFinite(origin) ||
            !IsFinite(velocity) ||
            !float.IsFinite(duration) ||
            duration <= 0f ||
            duration > MaximumDuration)
        {
            return;
        }

        double speed = Math.Sqrt(
            velocity.X * velocity.X +
            velocity.Y * velocity.Y +
            velocity.Z * velocity.Z);

        if (speed <= 0 ||
            speed > 8.0 ||
            speed * duration > 8.05)
        {
            return;
        }

        var key = (entityId, flightId);

        if (activeFlights.ContainsKey(key) ||
            activeFlights.Count >= MaximumActiveFlights)
        {
            return;
        }

        renderer.ClearCasterCharge(
            nativeClient,
            entityId);

        object? stage =
            renderer.GetStage(nativeClient);

        if (stage is null)
        {
            return;
        }

        Vec3d start = origin.Clone();
        Vec3d motion = velocity.Clone();

        var trail = new List<Vec3d>(TrailPointCount);

        NativeAnimationActor actor = animations.Add(
            stage,
            duration + ConfirmationGracePeriod,
            current =>
            {
                if (disposed || current.IsDead)
                {
                    current.Stop();
                    activeFlights.Remove(key);
                    return;
                }

                try
                {
                    float elapsed = Math.Clamp(
    current.Age,
    0f,
    duration);

                    Vec3d position = start.AddCopy(
                        motion.X * elapsed,
                        motion.Y * elapsed,
                        motion.Z * elapsed);

                    float pulse =
                        1f + 0.025f * MathF.Sin(elapsed * 8f);

                    // Continuous procedural flame.
                    renderer.RenderFlameTongue(
                        stage,
                        position,
                        FlameWidth * pulse,
                        FlameHeight * pulse);

                    // Continuous, frame-rate-independent trail.
                    trail.Clear();

                    float trailAge = Math.Min(
                        elapsed,
                        TrailDuration);

                    if (trailAge > 0.001f)
                    {
                        for (int i = 0; i < TrailPointCount; i++)
                        {
                            float fraction =
                                i / (float)(TrailPointCount - 1);

                            float sampleTime =
                                elapsed - trailAge * fraction;

                            trail.Add(start.AddCopy(
                                motion.X * sampleTime,
                                motion.Y * sampleTime,
                                motion.Z * sampleTime));
                        }

                        renderer.RenderFlameRibbon(
                            stage,
                            trail,
                            TrailWidth);
                    }

                    // Lightweight, frame-time-scaled embers.
                    if (current.Age < duration)
                    {
                        renderer.EmitEmbers(
                            stage,
                            position,
                            current.DeltaTime * EmbersPerSecond,
                            0.10f,
                            new Vec3f(
                                (float)(-motion.X * 0.08),
                                0.20f,
                                (float)(-motion.Z * 0.08)),
                            spread: 0.18f,
                            lifetime: 0.9f,
                            gravity: -0.05f,
                            size: 0.06f);
                    }
                    if (current.Age >= duration + ConfirmationGracePeriod)
                    {
                        current.Stop();
                        activeFlights.Remove(key);
                    }
                }
                catch
                {
                    current.Stop();
                    activeFlights.Remove(key);
                    throw;
                }
            });

        activeFlights.Add(key, actor);
    }
    public void Fail(
    object nativeClient,
    Vec3d position)
    {
        if (disposed || !IsFinite(position))
        {
            return;
        }

        renderer.RenderDissipation(
            nativeClient,
            position,
            "fire");
    }
    public void Arrive(
        object nativeClient,
        long entityId,
        int flightId,
        Vec3d position)
    {
        StopFlight(entityId, flightId);

        if (disposed || !IsFinite(position))
        {
            return;
        }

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

    public void Cancel(
    object nativeClient,
    long entityId,
    int flightId,
    Vec3d position)
    {
        bool existed =
            StopFlight(entityId, flightId);

        if (disposed ||
            !existed ||
            !IsFinite(position))
        {
            return;
        }

        renderer.RenderDissipation(
            nativeClient,
            position,
            "fire");
    }

    private bool StopFlight(
        long entityId,
        int flightId)
    {
        if (!activeFlights.Remove(
            (entityId, flightId),
            out NativeAnimationActor? actor))
        {
            return false;
        }

        actor.Stop();

        return true;
    }

    private static bool IsFinite(Vec3d position)
    {
        return double.IsFinite(position.X) &&
               double.IsFinite(position.Y) &&
               double.IsFinite(position.Z);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        foreach (var actor in activeFlights.Values)
        {
            actor.Stop();
        }

        activeFlights.Clear();
    }
}
