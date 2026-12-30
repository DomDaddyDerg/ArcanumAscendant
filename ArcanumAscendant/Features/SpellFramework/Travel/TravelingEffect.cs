
using System;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Travel;

internal sealed class TravelingEffect
{
    public Guid Id { get; } = Guid.NewGuid();

    private readonly Vec3d origin;
    private readonly Vec3d destination;
    private readonly Vec3d position;

    public Vec3d Origin => origin.Clone();
    public Vec3d Destination => destination.Clone();
    public Vec3d Position => position.Clone();

    public float Speed { get; }
    public double Distance { get; }
    public double Duration { get; }

    public double Elapsed { get; private set; }

    public double Progress =>
        Math.Clamp(Elapsed / Duration, 0.0, 1.0);

    public bool HasArrived => Elapsed >= Duration;

    public bool IsCancelled { get; private set; }

    public bool IsFinished =>
        HasArrived || IsCancelled;

    public TravelingEffect(
        Vec3d origin,
        Vec3d destination,
        float speed)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(destination);

        if (!IsFinite(origin) || !IsFinite(destination))
        {
            throw new ArgumentException(
                "Travel positions must be finite.");
        }

        if (!float.IsFinite(speed) || speed <= 0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(speed));
        }

        this.origin = origin.Clone();
        this.destination = destination.Clone();
        position = origin.Clone();

        Speed = speed;
        Distance = origin.DistanceTo(destination);

        if (!double.IsFinite(Distance) ||
            Distance <= 0.001)
        {
            throw new ArgumentException(
                "Travel distance must be positive and finite.");
        }

        Duration = Distance / Speed;
    }


    public Vec3d PreviewPosition(float deltaTime)
    {
        if (IsFinished ||
            !float.IsFinite(deltaTime) ||
            deltaTime <= 0f)
        {
            return Position;
        }

        double nextElapsed = Math.Min(
            Elapsed + deltaTime,
            Duration);

        double progress = Math.Clamp(
            nextElapsed / Duration,
            0.0,
            1.0);

        return new Vec3d(
            origin.X +
                (destination.X - origin.X) * progress,

            origin.Y +
                (destination.Y - origin.Y) * progress,

            origin.Z +
                (destination.Z - origin.Z) * progress);
    }

    public void Advance(float deltaTime)
    {
        if (IsFinished ||
            !float.IsFinite(deltaTime) ||
            deltaTime <= 0f)
        {
            return;
        }

        Vec3d next = PreviewPosition(deltaTime);

        Elapsed = Math.Min(
            Elapsed + deltaTime,
            Duration);

        position.X = next.X;
        position.Y = next.Y;
        position.Z = next.Z;
    }


    public void Cancel()
    {
        IsCancelled = true;
    }

    private static bool IsFinite(Vec3d value)
    {
        return double.IsFinite(value.X) &&
               double.IsFinite(value.Y) &&
               double.IsFinite(value.Z);
    }
}
