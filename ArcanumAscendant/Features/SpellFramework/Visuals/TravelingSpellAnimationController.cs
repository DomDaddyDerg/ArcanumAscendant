using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class TravelingSpellAnimationController : IDisposable
{
    private sealed class ActiveFlight
    {
        public NativeAnimationActor? Actor { get; set; }
    }

    private readonly ITravelingSpellRenderer renderer;
    private readonly NativeAnimationAdapter animations;
    private readonly TravelingSpellAnimationSettings settings;

    private readonly Dictionary<
        (long Entity, int Flight),
        ActiveFlight> activeFlights = new();

    private bool disposed;

    public TravelingSpellAnimationController(
        ITravelingSpellRenderer renderer,
        NativeAnimationAdapter animations,
        TravelingSpellAnimationSettings? settings = null)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        ArgumentNullException.ThrowIfNull(animations);

        this.renderer = renderer;
        this.animations = animations;

        this.settings = settings ??
            new TravelingSpellAnimationSettings();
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
            !IsValidFlight(origin, velocity, duration))
        {
            return;
        }

        PruneDeadFlights();

        var key = (entityId, flightId);

        if (activeFlights.ContainsKey(key) ||
            activeFlights.Count >= settings.MaximumActiveFlights)
        {
            return;
        }

        renderer.PrepareLaunch(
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

        var renderFrame = renderer.CreateFlightRenderer(
            nativeClient,
            stage);

        float lifetime =
            duration + settings.ConfirmationGracePeriod;

        var flight = new ActiveFlight();

        activeFlights.Add(key, flight);

        try
        {
            NativeAnimationActor actor = animations.Add(
                stage,
                lifetime,
                current =>
                {
                    flight.Actor ??= current;

                    if (disposed ||
                        !OwnsFlight(key, flight) ||
                        current.IsDead)
                    {
                        EndFlight(key, flight, current);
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

                        var frame =
                            new TravelingSpellAnimationFrame(
                                start,
                                motion,
                                position,
                                current.Age,
                                elapsed,
                                duration,
                                current.DeltaTime);

                        renderFrame(frame);

                        if (current.Age >= lifetime)
                        {
                            EndFlight(
                                key,
                                flight,
                                current);
                        }
                    }
                    catch
                    {
                        EndFlight(
                            key,
                            flight,
                            current);

                        throw;
                    }
                });

            flight.Actor = actor;

            if (disposed || !OwnsFlight(key, flight))
            {
                actor.Stop();
            }
        }
        catch (Exception ex)
        {
            try
            {
                flight.Actor?.Stop();

                RemoveOwnedFlight(key, flight);
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException(
                    "Animation launch and cleanup failed.",
                    ex,
                    cleanupError);
            }

            throw;
        }
    }

    private bool OwnsFlight(
        (long Entity, int Flight) key,
        ActiveFlight flight)
    {
        return activeFlights.TryGetValue(
                   key,
                   out var current) &&
               ReferenceEquals(current, flight);
    }

    private void RemoveOwnedFlight(
        (long Entity, int Flight) key,
        ActiveFlight flight)
    {
        if (OwnsFlight(key, flight))
        {
            activeFlights.Remove(key);
        }
    }

    private void EndFlight(
    (long Entity, int Flight) key,
    ActiveFlight flight,
    NativeAnimationActor actor)
    {
        flight.Actor ??= actor;

        actor.Stop();

        RemoveOwnedFlight(key, flight);
    }

    private void PruneDeadFlights()
    {
        foreach (var entry in activeFlights.ToArray())
        {
            if (entry.Value.Actor?.IsDead == true)
            {
                RemoveOwnedFlight(
                    entry.Key,
                    entry.Value);
            }
        }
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

        renderer.RenderArrival(
            nativeClient,
            position);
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

        renderer.RenderCancellation(
            nativeClient,
            position);
    }

    public void Fail(
        object nativeClient,
        Vec3d position)
    {
        if (disposed || !IsFinite(position))
        {
            return;
        }

        renderer.RenderFailure(
            nativeClient,
            position);
    }

    private bool IsValidFlight(
        Vec3d origin,
        Vec3d velocity,
        float duration)
    {
        if (!IsFinite(origin) ||
            !IsFinite(velocity) ||
            !float.IsFinite(duration) ||
            duration <= 0f ||
            duration > settings.MaximumDuration)
        {
            return false;
        }

        double speed = Math.Sqrt(
            velocity.X * velocity.X +
            velocity.Y * velocity.Y +
            velocity.Z * velocity.Z);

        return double.IsFinite(speed) &&
               speed > 0 &&
               speed <= settings.MaximumSpeed &&
               speed * duration <= settings.MaximumDistance;
    }

    private bool StopFlight(
    long entityId,
    int flightId)
    {
        var key = (entityId, flightId);

        if (!activeFlights.TryGetValue(
            key,
            out var flight))
        {
            return false;
        }

        flight.Actor?.Stop();

        RemoveOwnedFlight(key, flight);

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
        disposed = true;

        var errors = new List<Exception>();

        foreach (var entry in activeFlights.ToArray())
        {
            try
            {
                entry.Value.Actor?.Stop();

                RemoveOwnedFlight(
                    entry.Key,
                    entry.Value);
            }
            catch (Exception ex)
            {
                errors.Add(ex);
            }
        }

        if (errors.Count > 0)
        {
            throw new AggregateException(
                "Failed to stop one or more spell animations.",
                errors);
        }
    }
}