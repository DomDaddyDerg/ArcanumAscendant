using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ArcanumAscendant.Features.SpellFramework.Registration;
using System.Linq;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class TravelingSpellVisualRouter : IDisposable
{
    private sealed class VisualRoute
    {
        public TravelingSpellVisualRegistration Registration { get; }

        public TravelingSpellVisualDispatcher Dispatcher { get; }

        public ITravelingSpellRenderer Renderer { get; }

        public VisualRoute(
            TravelingSpellVisualRegistration registration)
        {
            Registration = registration;

            Dispatcher =
                new TravelingSpellVisualDispatcher(
                    registration.Events);

            Renderer = registration.CreateRenderer();
        }
    }

    private readonly TravelingSpellVisualMessageDecoder decoder =
        new();

    private readonly NativeAnimationAdapter animations =
        new();

    private readonly Dictionary<string, VisualRoute> routes =
        new(StringComparer.Ordinal);

    private readonly ConditionalWeakTable<
        object,
        Dictionary<VisualRoute, TravelingSpellAnimationController>>
        clients = new();

    private readonly ConditionalWeakTable<object, object>
    releasedClients = new();

    private readonly HashSet<TravelingSpellAnimationController>
        pendingCleanup = new();
    private bool disposed;

    public TravelingSpellVisualRouter(
        IEnumerable<SpellRegistration> registrations)
    {
        ArgumentNullException.ThrowIfNull(registrations);

        foreach (var registration in registrations)
        {
            if (registration.Visuals is null)
            {
                continue;
            }

            RegisterRoute(registration.Visuals);
        }
    }

    private void RegisterRoute(
        TravelingSpellVisualRegistration registration)
    {
        var route = new VisualRoute(registration);

        routes.Add(registration.Events.Launch, route);
        routes.Add(registration.Events.Arrival, route);
        routes.Add(registration.Events.Cancel, route);
        routes.Add(registration.Events.Failure, route);
    }

    public bool TryHandle(
    object nativeClient,
    object nativeMessage)
    {
        if (disposed ||
            releasedClients.TryGetValue(nativeClient, out _))
        {
            return false;
        }

        string? kind =
            decoder.GetEventKind(nativeMessage);

        if (kind is null ||
            !routes.TryGetValue(kind, out var route))
        {
            return false;
        }

        TravelingSpellVisualMessage message =
            decoder.Decode(
                nativeMessage,
                route.Registration.Events);

        var controllers = clients.GetValue(
            nativeClient,
            _ => new Dictionary<
                VisualRoute,
                TravelingSpellAnimationController>());

        if (!controllers.TryGetValue(
            route,
            out var controller))
        {
            controller =
                new TravelingSpellAnimationController(
                    route.Renderer,
                    animations,
                    route.Registration.Settings);

            controllers.Add(route, controller);
        }

        route.Dispatcher.Dispatch(
            nativeClient,
            message,
            controller);

        return true;
    }

    public bool RecognizesMessage(object nativeMessage)
    {
        string? kind =
            decoder.GetEventKind(nativeMessage);

        return kind is not null &&
               routes.ContainsKey(kind);
    }

    public void ReleaseClient(object nativeClient)
    {
        releasedClients.GetValue(
            nativeClient,
            _ => new object());

        if (clients.TryGetValue(
            nativeClient,
            out var controllers))
        {
            QueueControllers(controllers);

            clients.Remove(nativeClient);
        }

        DisposePendingControllers();
    }

    private void QueueControllers(
    Dictionary<
        VisualRoute,
        TravelingSpellAnimationController> controllers)
    {
        foreach (var controller in controllers.Values)
        {
            pendingCleanup.Add(controller);
        }

        controllers.Clear();
    }

    private void DisposePendingControllers()
    {
        var errors = new List<Exception>();

        foreach (var controller in pendingCleanup.ToArray())
        {
            try
            {
                controller.Dispose();

                pendingCleanup.Remove(controller);
            }
            catch (Exception ex)
            {
                errors.Add(ex);
            }
        }

        if (errors.Count > 0)
        {
            throw new AggregateException(
                "Failed to dispose visual controllers.",
                errors);
        }
    }

    public void Dispose()
    {
        disposed = true;

        foreach (var entry in clients)
        {
            QueueControllers(entry.Value);
        }

        clients.Clear();

        DisposePendingControllers();

        routes.Clear();
    }
}