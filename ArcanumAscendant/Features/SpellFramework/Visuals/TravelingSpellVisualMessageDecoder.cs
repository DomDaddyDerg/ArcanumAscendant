using System;
using System.Reflection;
using ArcanumAscendant.Infrastructure.Reflection;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class TravelingSpellVisualMessageDecoder
{
    private readonly Type messageType;

    private readonly FieldInfo kind;
    private readonly FieldInfo entity;
    private readonly FieldInfo extra;
    private readonly FieldInfo session;
    private readonly FieldInfo slot;

    private readonly FieldInfo x;
    private readonly FieldInfo y;
    private readonly FieldInfo z;

    private readonly FieldInfo dx;
    private readonly FieldInfo dy;
    private readonly FieldInfo dz;

    private readonly FieldInfo value;
    private readonly FieldInfo known;

    public TravelingSpellVisualMessageDecoder()
    {
        messageType =
            NativeReflection.RequireType("Epic.Message");

        kind = NativeReflection.RequireField(
            messageType, "Kind", typeof(string));

        entity = NativeReflection.RequireField(
            messageType, "Entity", typeof(long));

        extra = NativeReflection.RequireField(
            messageType, "Extra", typeof(int));

        session = NativeReflection.RequireField(
            messageType, "Session", typeof(int));

        slot = NativeReflection.RequireField(
            messageType, "Slot", typeof(int));

        x = NativeReflection.RequireField(
            messageType, "X", typeof(double));

        y = NativeReflection.RequireField(
            messageType, "Y", typeof(double));

        z = NativeReflection.RequireField(
            messageType, "Z", typeof(double));

        dx = NativeReflection.RequireField(
            messageType, "Dx", typeof(float));

        dy = NativeReflection.RequireField(
            messageType, "Dy", typeof(float));

        dz = NativeReflection.RequireField(
            messageType, "Dz", typeof(float));

        value = NativeReflection.RequireField(
            messageType, "Value", typeof(float));

        known = NativeReflection.RequireField(
            messageType, "Known", typeof(bool));
    }

    public string? GetEventKind(object message)
    {
        if (!messageType.IsInstanceOfType(message))
        {
            return null;
        }

        return kind.GetValue(message) as string;
    }

    public bool IsMessage(
        object message,
        TravelingSpellVisualEvents events)
    {
        return events.Contains(GetEventKind(message));
    }

    public TravelingSpellVisualMessage Decode(
        object message,
        TravelingSpellVisualEvents events)
    {
        if (!IsMessage(message, events))
        {
            throw new ArgumentException(
                "Not a recognized traveling spell visual message.",
                nameof(message));
        }

        return new TravelingSpellVisualMessage(
            Read<string>(kind, message),
            Read<long>(entity, message),
            Read<int>(extra, message),
            Read<int>(session, message),
            Read<int>(slot, message),

            new Vec3d(
                Read<double>(x, message),
                Read<double>(y, message),
                Read<double>(z, message)),

            new Vec3d(
                Read<float>(dx, message),
                Read<float>(dy, message),
                Read<float>(dz, message)),

            Read<float>(value, message),
            Read<bool>(known, message));
    }

    private static T Read<T>(
        FieldInfo field,
        object message)
    {
        return (T)field.GetValue(message)!;
    }
}