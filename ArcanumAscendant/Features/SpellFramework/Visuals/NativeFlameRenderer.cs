using System;
using System.Reflection;
using ArcanumAscendant.Infrastructure.Reflection;
using Vintagestory.API.MathTools;
using System.Collections.Generic;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class NativeFlameRenderer
{
    private readonly FieldInfo fireField;
    private readonly FieldInfo goneField;

    private readonly PropertyInfo sceneProperty;

    private readonly MethodInfo fireMethod;
    private readonly MethodInfo clearCasterOrbsMethod;
    private readonly MethodInfo burnMethod;
    private readonly MethodInfo tongueMethod;
    private readonly MethodInfo embersMethod;
    private readonly MethodInfo ribbonMethod;
    private readonly object ribbonSurface;
    private readonly MethodInfo playDissipateMethod;
    private readonly MethodInfo dissipateWispsMethod;

    public NativeFlameRenderer()
    {
        Type clientType =
            NativeReflection.RequireType("Epic.Client");

        Type pyreType =
            NativeReflection.RequireType("Epic.Pyre");

        Type stageType =
            NativeReflection.RequireType("Epic.Stage");

        Type flameKitType =
            NativeReflection.RequireType("Epic.FlameKit");

        Type kindlingType =
            NativeReflection.RequireType("Epic.Kindling");

        Type toneType =
            NativeReflection.RequireType("Epic.Tone");

        Type surfType =
            NativeReflection.RequireType("Epic.Surf");

        Type nullableToneType =
            typeof(Nullable<>).MakeGenericType(toneType);

        playDissipateMethod = NativeReflection.RequireMethod(
            pyreType,
            "PlayDissipate",
            typeof(void),
            false,
            typeof(string),
            typeof(Vec3d));

        dissipateWispsMethod = NativeReflection.RequireMethod(
            pyreType,
            "DissipateWisps",
            typeof(void),
            false,
            typeof(Vec3d),
            typeof(string),
            typeof(float));

        burnMethod = NativeReflection.RequireMethod(
            kindlingType,
            "Burn",
            typeof(void),
            true,
            stageType,
            typeof(Vec3d),
            typeof(float),
            typeof(Vec3d),
            typeof(float),
            typeof(string),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(int),
            nullableToneType);

        tongueMethod = NativeReflection.RequireMethod(
            kindlingType,
            "Tongue",
            typeof(void),
            true,
            stageType,
            typeof(Vec3d),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float));

        embersMethod = NativeReflection.RequireMethod(
            kindlingType,
            "Embers",
            typeof(void),
            true,
            stageType,
            typeof(Vec3d),
            typeof(float),
            typeof(float),
            typeof(Vec3f),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float));

        if (!surfType.IsValueType)
        {
            throw new InvalidOperationException(
                "Unexpected native flame surface structure.");
        }

        FieldInfo lickField = NativeReflection.RequireField(
            kindlingType,
            "Lick",
            surfType,
            true);

        ribbonSurface = lickField.GetValue(null)
            ?? throw new InvalidOperationException(
                "Native flame surface is unavailable.");

        SetSurfaceFloat(surfType, ribbonSurface, "Freq", 5f);
        SetSurfaceFloat(surfType, ribbonSurface, "Erode", 0.52f);
        SetSurfaceFloat(surfType, ribbonSurface, "Near", 1.6f);

        ribbonMethod = NativeReflection.RequireMethod(
            stageType,
            "Ribbon",
            typeof(void),
            false,
            typeof(IReadOnlyList<Vec3d>),
            surfType.MakeByRefType(),
            typeof(Func<float, float>),
            typeof(Func<float, float>),
            typeof(int));

        fireField = NativeReflection.RequireField(
            clientType,
            "fire",
            pyreType);

        goneField = NativeReflection.RequireField(
            pyreType,
            "gone",
            typeof(bool));

        sceneProperty = NativeReflection.RequireProperty(
            pyreType,
            "Scene",
            stageType);

        clearCasterOrbsMethod =
            NativeReflection.RequireMethod(
                pyreType,
                "ClearCasterOrbs",
                typeof(void),
                false,
                typeof(long));

        fireMethod = NativeReflection.RequireMethod(
            flameKitType,
            "Fire",
            typeof(void),
            true,
            stageType,
            typeof(Vec3d),
            typeof(int),
            typeof(float),
            typeof(Vec3f),
            typeof(float),
            typeof(float),
            typeof(float));
    }
    public void RenderDissipation(
    object nativeClient,
    Vec3d position,
    string element,
    float radius = 0.2f)
    {
        if (!double.IsFinite(position.X) ||
            !double.IsFinite(position.Y) ||
            !double.IsFinite(position.Z) ||
            !float.IsFinite(radius) ||
            radius <= 0f ||
            string.IsNullOrWhiteSpace(element))
        {
            return;
        }

        object? pyre = GetActivePyre(nativeClient);

        if (pyre is null)
        {
            return;
        }

        playDissipateMethod.Invoke(
            pyre,
            new object[]
            {
            element,
            position
            });

        dissipateWispsMethod.Invoke(
            pyre,
            new object[]
            {
            position,
            element,
            radius
            });
    }
    public void RenderFlameRibbon(
    object stage,
    IReadOnlyList<Vec3d> points,
    float width)
    {
        if (points.Count < 2 ||
            !float.IsFinite(width) ||
            width <= 0f)
        {
            return;
        }

        Func<float, float> taper =
            t => width * (1f - 0.85f * t);

        Func<float, float> density =
            t => 1f - 0.85f * t;

        ribbonMethod.Invoke(
            stage,
            new object[]
            {
            points,
            ribbonSurface,
            taper,
            density,
            16
            });
    }
    private static void SetSurfaceFloat(
    Type surfaceType,
    object surface,
    string fieldName,
    float value)
    {
        FieldInfo field = NativeReflection.RequireField(
            surfaceType,
            fieldName,
            typeof(float));

        field.SetValue(surface, value);
    }

    public object? GetStage(object nativeClient)
    {
        object? pyre = GetActivePyre(nativeClient);

        return pyre is null
            ? null
            : sceneProperty.GetValue(pyre);
    }

    public void ClearCasterCharge(
        object nativeClient,
        long entityId)
    {
        object? pyre = GetActivePyre(nativeClient);

        if (pyre is null)
        {
            return;
        }

        clearCasterOrbsMethod.Invoke(
            pyre,
            new object[] { entityId });
    }

    public void EmitFire(
        object stage,
        Vec3d position,
        int count,
        float radius,
        Vec3f velocity,
        float spread,
        float lifetime,
        float size)
    {
        fireMethod.Invoke(
            null,
            new object[]
            {
                stage,
                position,
                count,
                radius,
                velocity,
                spread,
                lifetime,
                size
            });
    }

    private object? GetActivePyre(
        object nativeClient)
    {
        object? pyre =
            fireField.GetValue(nativeClient);

        if (pyre is null ||
            goneField.GetValue(pyre) is true)
        {
            return null;
        }

        return pyre;
    }

    public void RenderFlameBody(
        object stage,
        Vec3d position,
        float radius,
        float intensity,
        float stretch = 1.2f)
    {
        burnMethod.Invoke(
            null,
            new object?[]
            {
            stage,
            position,
            radius,
            new Vec3d(0, 1, 0),
            intensity,
            "fx/fire-coal",
            stretch,
            0f,
            0.65f,
            190,
            null
            });
    }
    public void RenderFlameTongue(
    object stage,
    Vec3d position,
    float width,
    float height,
    float yaw = 0f,
    float erosion = 0f)
    {
        tongueMethod.Invoke(
            null,
            new object[]
            {
            stage,
            position,
            width,
            height,
            yaw,
            erosion
            });
    }

    public void EmitEmbers(
        object stage,
        Vec3d position,
        float count,
        float radius,
        Vec3f velocity,
        float spread = 0.3f,
        float lifetime = 1.2f,
        float gravity = -0.05f,
        float size = 0.22f)
    {
        if (!float.IsFinite(count) || count <= 0f)
            return;

        embersMethod.Invoke(
            null,
            new object[]
            {
            stage,
            position,
            count,
            radius,
            velocity,
            spread,
            lifetime,
            gravity,
            size
            });
    }
}
