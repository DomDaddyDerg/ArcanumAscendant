
using System;
using System.Reflection;
using HarmonyLib;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.Utility.Ignition;

internal sealed class IgnitionVisualMessageDecoder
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

    public IgnitionVisualMessageDecoder()
    {
        messageType =
            AccessTools.TypeByName("Epic.Message")
            ?? throw new TypeLoadException("Epic.Message");

        kind = RequireField("Kind", typeof(string));
        entity = RequireField("Entity", typeof(long));
        extra = RequireField("Extra", typeof(int));
        session = RequireField("Session", typeof(int));
        slot = RequireField("Slot", typeof(int));

        x = RequireField("X", typeof(double));
        y = RequireField("Y", typeof(double));
        z = RequireField("Z", typeof(double));

        dx = RequireField("Dx", typeof(float));
        dy = RequireField("Dy", typeof(float));
        dz = RequireField("Dz", typeof(float));

        value = RequireField("Value", typeof(float));
        known = RequireField("Known", typeof(bool));
    }

    public bool IsIgnitionMessage(object message)
    {
        if (!messageType.IsInstanceOfType(message))
        {
            return false;
        }

        string? eventKind =
            kind.GetValue(message) as string;

        return eventKind is
            NativeIgnitionVisualAdapter.LaunchEvent or
            NativeIgnitionVisualAdapter.ArrivalEvent or
            NativeIgnitionVisualAdapter.CancelEvent or
            NativeIgnitionVisualAdapter.FailureEvent;
    }

    public IgnitionVisualMessage Decode(
        object message)
    {
        if (!IsIgnitionMessage(message))
        {
            throw new ArgumentException(
                "Not an Ignition visual message.",
                nameof(message));
        }

        return new IgnitionVisualMessage(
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

    private FieldInfo RequireField(
        string name,
        Type expectedType)
    {
        FieldInfo field =
            AccessTools.Field(messageType, name)
            ?? throw new MissingFieldException(
                messageType.FullName,
                name);

        if (field.IsStatic ||
            field.FieldType != expectedType)
        {
            throw new InvalidOperationException(
                $"Unexpected native message field: {name}");
        }

        return field;
    }
}
