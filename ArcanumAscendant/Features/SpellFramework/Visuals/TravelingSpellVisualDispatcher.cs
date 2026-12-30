using System;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class TravelingSpellVisualDispatcher
{
    private readonly TravelingSpellVisualEvents events;

    public TravelingSpellVisualDispatcher(
        TravelingSpellVisualEvents events)
    {
        ArgumentNullException.ThrowIfNull(events);

        this.events = events;
    }

    public void Dispatch(
        object nativeClient,
        TravelingSpellVisualMessage message,
        TravelingSpellAnimationController controller)
    {
        if (message.Kind == events.Launch)
        {
            controller.Launch(
                nativeClient,
                message.EntityId,
                message.FlightId,
                message.Position,
                message.Velocity,
                message.Duration);

            return;
        }

        if (message.Kind == events.Arrival)
        {
            if (message.Success)
            {
                controller.Arrive(
                    nativeClient,
                    message.EntityId,
                    message.FlightId,
                    message.Position);
            }
            else
            {
                controller.Cancel(
                    nativeClient,
                    message.EntityId,
                    message.FlightId,
                    message.Position);
            }

            return;
        }

        if (message.Kind == events.Cancel)
        {
            controller.Cancel(
                nativeClient,
                message.EntityId,
                message.FlightId,
                message.Position);

            return;
        }

        if (message.Kind == events.Failure)
        {
            controller.Fail(
                nativeClient,
                message.Position);

            return;
        }

        throw new ArgumentException(
            $"Unrecognized visual event: {message.Kind}",
            nameof(message));
    }
}