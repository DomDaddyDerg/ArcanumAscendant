
using System;
using System.Collections.Generic;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ArcanumAscendant.Features.SpellFramework.Travel;

internal sealed class TravelingEffectController : IDisposable
{
    private const int TickIntervalMs = 50;
    private const int MaximumActiveEffects = 128;

    private readonly ICoreServerAPI api;

    private readonly Dictionary<Guid, ActiveEffect> effects =
        new();

    private readonly long listenerId;

    private bool disposed;

    public int Count => effects.Count;

    private sealed record ActiveEffect(
        TravelingEffect Effect,
        Func<Vec3d, Vec3d, bool> CanTravel,
        Action<TravelingEffect> OnArrival,
        Action<TravelingEffect> OnCancelled);

    public TravelingEffectController(ICoreServerAPI api)
    {
        ArgumentNullException.ThrowIfNull(api);

        this.api = api;

        listenerId = api.Event.RegisterGameTickListener(
            Tick,
            TickIntervalMs);

        api.Logger.Notification(
            "[Arcanum Ascendant] Traveling effect controller initialized.");
    }

    public bool TryStart(
        TravelingEffect effect,
        Func<Vec3d, Vec3d, bool> canTravel,
        Action<TravelingEffect> onArrival,
        Action<TravelingEffect> onCancelled)
    {
        ArgumentNullException.ThrowIfNull(effect);
        ArgumentNullException.ThrowIfNull(canTravel);
        ArgumentNullException.ThrowIfNull(onArrival);
        ArgumentNullException.ThrowIfNull(onCancelled);

        if (disposed ||
            effect.IsFinished ||
            effects.Count >= MaximumActiveEffects)
        {
            return false;
        }

        return effects.TryAdd(
            effect.Id,
            new ActiveEffect(
                effect,
                canTravel,
                onArrival,
                onCancelled));
    }

    public bool Cancel(Guid id)
    {
        if (!effects.Remove(id, out ActiveEffect? active))
        {
            return false;
        }

        active.Effect.Cancel();

        InvokeSafely(
            active.OnCancelled,
            active.Effect);

        return true;
    }

    private void Tick(float deltaTime)
    {
        if (disposed ||
            effects.Count == 0 ||
            !float.IsFinite(deltaTime) ||
            deltaTime <= 0f)
        {
            return;
        }

        var snapshot = new List<ActiveEffect>(
            effects.Values);

        foreach (ActiveEffect active in snapshot)
        {
            TravelingEffect effect = active.Effect;

            if (!effects.ContainsKey(effect.Id))
            {
                continue;
            }

            try
            {
                if (effect.IsCancelled)
                {
                    Cancel(effect.Id);
                    continue;
                }


                Vec3d previous = effect.Position;

                Vec3d proposed = effect.PreviewPosition(
                    deltaTime);

                if (!active.CanTravel(previous, proposed))
                {
                    Cancel(effect.Id);
                    continue;
                }

                effect.Advance(deltaTime);


                if (effect.HasArrived &&
                    effects.Remove(effect.Id))
                {
                    InvokeSafely(
                        active.OnArrival,
                        effect);
                }
            }
            catch (Exception ex)
            {
                api.Logger.Error(
                    $"[Arcanum Ascendant] Traveling effect " +
                    $"{effect.Id} failed: {ex}");

                Cancel(effect.Id);
            }
        }
    }

    private void InvokeSafely(
        Action<TravelingEffect> callback,
        TravelingEffect effect)
    {
        try
        {
            callback(effect);
        }
        catch (Exception ex)
        {
            api.Logger.Error(
                $"[Arcanum Ascendant] Traveling effect " +
                $"callback failed: {ex}");
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        try
        {
            api.Event.UnregisterGameTickListener(
                listenerId);
        }
        finally
        {
            var remaining = new List<Guid>(
                effects.Keys);

            foreach (Guid id in remaining)
            {
                Cancel(id);
            }

            effects.Clear();
        }

        api.Logger.Notification(
            "[Arcanum Ascendant] Traveling effect controller disposed.");
    }
}
