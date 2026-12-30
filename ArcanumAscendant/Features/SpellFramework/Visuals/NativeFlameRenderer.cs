using System;
using System.Reflection;
using HarmonyLib;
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
        Type clientType = RequireType("Epic.Client");
        Type pyreType = RequireType("Epic.Pyre");
        Type stageType = RequireType("Epic.Stage");
        Type flameKitType = RequireType("Epic.FlameKit");

        Type kindlingType = RequireType("Epic.Kindling");
        Type toneType = RequireType("Epic.Tone");

        Type nullableToneType =
            typeof(Nullable<>).MakeGenericType(toneType);

        playDissipateMethod = AccessTools.Method(
            pyreType,
            "PlayDissipate",
            new[]
            {
                typeof(string),
                typeof(Vec3d)
            })
            ?? throw new MissingMethodException(
                pyreType.FullName,
                "PlayDissipate");

                dissipateWispsMethod = AccessTools.Method(
                    pyreType,
                    "DissipateWisps",
                    new[]
                    {
                typeof(Vec3d),
                typeof(string),
                typeof(float)
                    })
                    ?? throw new MissingMethodException(
                        pyreType.FullName,
                        "DissipateWisps");

                if (playDissipateMethod.IsStatic ||
                    playDissipateMethod.ReturnType != typeof(void) ||
                    dissipateWispsMethod.IsStatic ||
                    dissipateWispsMethod.ReturnType != typeof(void))
                {
                    throw new InvalidOperationException(
                        "Unexpected native dissipation method signatures.");
                }

                burnMethod = AccessTools.Method(
                    kindlingType,
                    "Burn",
                    new[]
                    {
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
                nullableToneType
                    })
                    ?? throw new MissingMethodException(
                        kindlingType.FullName,
                        "Burn");
                tongueMethod = AccessTools.Method(
            kindlingType,
            "Tongue",
            new[]
            {
                stageType,
                typeof(Vec3d),
                typeof(float),
                typeof(float),
                typeof(float),
                typeof(float)
            })
            ?? throw new MissingMethodException(
                kindlingType.FullName,
                "Tongue");

        embersMethod = AccessTools.Method(
            kindlingType,
            "Embers",
            new[]
            {
        stageType,
        typeof(Vec3d),
        typeof(float),
        typeof(float),
        typeof(Vec3f),
        typeof(float),
        typeof(float),
        typeof(float),
        typeof(float)
            })
            ?? throw new MissingMethodException(
                kindlingType.FullName,
                "Embers");
        Type surfType = RequireType("Epic.Surf");

        FieldInfo lickField = AccessTools.Field(
            kindlingType,
            "Lick")
            ?? throw new MissingFieldException(
                kindlingType.FullName,
                "Lick");

        if (!surfType.IsValueType ||
            !lickField.IsStatic ||
            lickField.FieldType != surfType)
        {
            throw new InvalidOperationException(
                "Unexpected native flame surface structure.");
        }

        ribbonSurface = lickField.GetValue(null)
            ?? throw new InvalidOperationException(
                "Native flame surface is unavailable.");

        SetSurfaceFloat(surfType, ribbonSurface, "Freq", 5f);
        SetSurfaceFloat(surfType, ribbonSurface, "Erode", 0.52f);
        SetSurfaceFloat(surfType, ribbonSurface, "Near", 1.6f);

        ribbonMethod = AccessTools.Method(
            stageType,
            "Ribbon",
            new[]
            {
        typeof(IReadOnlyList<Vec3d>),
        surfType.MakeByRefType(),
        typeof(Func<float, float>),
        typeof(Func<float, float>),
        typeof(int)
            })
            ?? throw new MissingMethodException(
                stageType.FullName,
                "Ribbon");

        if (ribbonMethod.IsStatic ||
            ribbonMethod.ReturnType != typeof(void))
        {
            throw new InvalidOperationException(
                "Unexpected native Ribbon method signature.");
        }
        if (!tongueMethod.IsStatic ||
            tongueMethod.ReturnType != typeof(void))
        {
            throw new InvalidOperationException(
                "Unexpected native Tongue method signature.");
        }

        if (!embersMethod.IsStatic ||
            embersMethod.ReturnType != typeof(void))
        {
            throw new InvalidOperationException(
                "Unexpected native Embers method signature.");
        }
        if (!burnMethod.IsStatic ||
            burnMethod.ReturnType != typeof(void))
        {
            throw new InvalidOperationException(
                "Unexpected native Kindling.Burn signature.");
        }

        fireField = AccessTools.Field(
            clientType,
            "fire")
            ?? throw new MissingFieldException(
                clientType.FullName,
                "fire");

        goneField = AccessTools.Field(
            pyreType,
            "gone")
            ?? throw new MissingFieldException(
                pyreType.FullName,
                "gone");

        sceneProperty = AccessTools.Property(
            pyreType,
            "Scene")
            ?? throw new MissingMemberException(
                pyreType.FullName,
                "Scene");

        clearCasterOrbsMethod = AccessTools.Method(
            pyreType,
            "ClearCasterOrbs",
            new[] { typeof(long) })
            ?? throw new MissingMethodException(
                pyreType.FullName,
                "ClearCasterOrbs");

        fireMethod = AccessTools.Method(
            flameKitType,
            "Fire",
            new[]
            {
                stageType,
                typeof(Vec3d),
                typeof(int),
                typeof(float),
                typeof(Vec3f),
                typeof(float),
                typeof(float),
                typeof(float)
            })
            ?? throw new MissingMethodException(
                flameKitType.FullName,
                "Fire");

        if (fireField.FieldType != pyreType ||
            goneField.FieldType != typeof(bool) ||
            sceneProperty.PropertyType != stageType ||
            !fireMethod.IsStatic ||
            fireMethod.ReturnType != typeof(void) ||
            clearCasterOrbsMethod.IsStatic ||
            clearCasterOrbsMethod.ReturnType != typeof(void))
        {
            throw new InvalidOperationException(
                "Unexpected native flame renderer structure.");
        }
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
        FieldInfo field = AccessTools.Field(
            surfaceType,
            fieldName)
            ?? throw new MissingFieldException(
                surfaceType.FullName,
                fieldName);

        if (field.IsStatic ||
            field.FieldType != typeof(float))
        {
            throw new InvalidOperationException(
                $"Unexpected native surface field: {fieldName}");
        }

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

    private static Type RequireType(string name)
    {
        return AccessTools.TypeByName(name)
            ?? throw new TypeLoadException(name);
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
