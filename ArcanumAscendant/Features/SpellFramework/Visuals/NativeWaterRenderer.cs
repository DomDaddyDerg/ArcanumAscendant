
using System;
using System.Reflection;
using ArcanumAscendant.Infrastructure.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class NativeWaterRenderer
{
    private const int WaterColor = 0xBFE5FF;
    private const int SteamColor = 0xE8F1F4;

    private readonly FieldInfo fireField;
    private readonly FieldInfo goneField;

    private readonly PropertyInfo sceneProperty;
    private readonly PropertyInfo lowQualityProperty;
    private readonly PropertyInfo fullQualityProperty;

    private readonly MethodInfo clearCasterOrbsMethod;
    private readonly MethodInfo drawMethod;
    private readonly MethodInfo lensMethod;
    private readonly MethodInfo cubesMethod;
    private readonly MethodInfo puffsMethod;
    private readonly MethodInfo playMethod;

    private readonly object waterSurface;
    private readonly object foamSurface;

    public NativeWaterRenderer()
    {
        Type clientType =
            NativeReflection.RequireType("Epic.Client");

        Type pyreType =
            NativeReflection.RequireType("Epic.Pyre");

        Type stageType =
            NativeReflection.RequireType("Epic.Stage");

        Type surfType =
            NativeReflection.RequireType("Epic.Surf");

        if (!surfType.IsValueType)
        {
            throw new InvalidOperationException(
                "Unexpected native water surface structure.");
        }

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

        lowQualityProperty =
            NativeReflection.RequireProperty(
                stageType,
                "Low",
                typeof(bool));

        fullQualityProperty =
            NativeReflection.RequireProperty(
                stageType,
                "Full",
                typeof(bool));

        clearCasterOrbsMethod =
            NativeReflection.RequireMethod(
                pyreType,
                "ClearCasterOrbs",
                typeof(void),
                false,
                typeof(long));

        drawMethod = NativeReflection.RequireMethod(
            stageType,
            "Draw",
            typeof(void),
            false,
            typeof(string),
            surfType.MakeByRefType(),
            typeof(Vec3d),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float));

        lensMethod = NativeReflection.RequireMethod(
            stageType,
            "Lens",
            typeof(void),
            false,
            typeof(Vec3d),
            typeof(float),
            typeof(float),
            typeof(int),
            typeof(float));

        cubesMethod = NativeReflection.RequireMethod(
            stageType,
            "Cubes",
            typeof(void),
            false,
            typeof(Vec3d),
            typeof(int),
            typeof(int),
            typeof(float),
            typeof(Vec3f),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(bool),
            typeof(bool));

        puffsMethod = NativeReflection.RequireMethod(
            stageType,
            "Puffs",
            typeof(void),
            false,
            typeof(Vec3d),
            typeof(int),
            typeof(int),
            typeof(float),
            typeof(Vec3f),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(int),
            typeof(bool));

        playMethod = NativeReflection.RequireMethod(
            stageType,
            "Play",
            typeof(ILoadedSound),
            false,
            typeof(string),
            typeof(Vec3d),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(float),
            typeof(bool),
            typeof(int));

        waterSurface = NativeReflection.RequireField(
            surfType,
            "Water",
            surfType,
            true).GetValue(null)
            ?? throw new InvalidOperationException(
                "Native water surface is unavailable.");

        foamSurface = NativeReflection.RequireField(
            surfType,
            "Foam",
            surfType,
            true).GetValue(null)
            ?? throw new InvalidOperationException(
                "Native foam surface is unavailable.");

        ConfigureSurfaces(surfType);
    }

    private void ConfigureSurfaces(Type surfType)
    {
        SetSurfaceFloat(
            surfType, waterSurface, "Glow", 0f);

        SetSurfaceFloat(
            surfType, waterSurface, "Wobble", 0.012f);

        SetSurfaceFloat(
            surfType, waterSurface, "WobbleFreq", 8f);

        SetSurfaceFloat(
            surfType, waterSurface, "WobbleSpeed", 5f);

        SetSurfaceFloat(
            surfType, waterSurface, "Pixel", 0f);

        SetSurfaceFloat(
            surfType, waterSurface, "Shine", 0.3f);

        SetSurfaceFloat(
            surfType, foamSurface, "Glow", 0f);

        SetSurfaceFloat(
            surfType, foamSurface, "Wobble", 0.012f);

        SetSurfaceFloat(
            surfType, foamSurface, "WobbleFreq", 8f);

        SetSurfaceFloat(
            surfType, foamSurface, "WobbleSpeed", 5f);

        SetSurfaceFloat(
            surfType, foamSurface, "Erode", 1.05f);

        SetSurfaceFloat(
            surfType, foamSurface, "Pixel", 0f);
    }

    private static void SetSurfaceFloat(
        Type surfaceType,
        object surface,
        string fieldName,
        float value)
    {
        NativeReflection.RequireField(
            surfaceType,
            fieldName,
            typeof(float))
            .SetValue(surface, value);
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

    public object? GetStage(object nativeClient)
    {
        object? pyre =
            GetActivePyre(nativeClient);

        return pyre is null
            ? null
            : sceneProperty.GetValue(pyre);
    }

    public void ClearCasterCharge(
        object nativeClient,
        long entityId)
    {
        object? pyre =
            GetActivePyre(nativeClient);

        if (pyre is null)
        {
            return;
        }

        clearCasterOrbsMethod.Invoke(
            pyre,
            new object[] { entityId });
    }

    private bool IsLowQuality(object stage)
    {
        return lowQualityProperty.GetValue(stage)
            is true;
    }

    private bool IsFullQuality(object stage)
    {
        return fullQualityProperty.GetValue(stage)
            is true;
    }

    public void RenderWaterball(
        object stage,
        Vec3d position,
        float radius,
        float stretch = 1f,
        float yaw = 0f,
        float pitch = 0f)
    {
        if (!float.IsFinite(radius) ||
            radius <= 0f ||
            !float.IsFinite(stretch) ||
            stretch <= 0f)
        {
            return;
        }

        if (!IsLowQuality(stage))
        {
            lensMethod.Invoke(
                stage,
                new object[]
                {
                    position,
                    radius * 1.02f,
                    1.2f,
                    0xFFFFFF,
                    0f
                });
        }

        DrawSphere(
            stage,
            waterSurface,
            position,
            radius,
            stretch,
            yaw,
            pitch);

        if (IsFullQuality(stage))
        {
            DrawSphere(
                stage,
                foamSurface,
                position,
                radius * 1.02f,
                stretch,
                yaw,
                pitch);
        }
    }

    private void DrawSphere(
        object stage,
        object surface,
        Vec3d position,
        float radius,
        float stretch,
        float yaw,
        float pitch)
    {
        drawMethod.Invoke(
            stage,
            new object[]
            {
                "sphere",
                surface,
                position,
                radius,
                radius,
                radius * stretch,
                yaw,
                pitch,
                0f
            });
    }

    public void EmitDroplets(
        object stage,
        Vec3d position,
        int count,
        float radius,
        Vec3f velocity,
        float spread,
        float lifetime,
        float size)
    {
        if (count <= 0 ||
            lifetime <= 0f ||
            size <= 0f)
        {
            return;
        }

        cubesMethod.Invoke(
            stage,
            new object[]
            {
                position,
                count,
                WaterColor,
                radius,
                velocity,
                spread,
                lifetime,
                1f,
                size,
                false,
                true
            });
    }

    public void EmitSteam(
        object stage,
        Vec3d position,
        int count = 8)
    {
        if (count <= 0)
        {
            return;
        }

        puffsMethod.Invoke(
            stage,
            new object[]
            {
                position,
                count,
                SteamColor,
                0.15f,
                new Vec3f(0f, 0.75f, 0f),
                0.35f,
                1.1f,
                -0.05f,
                0.13f,
                115,
                false
            });
    }

    public void RenderSplash(
        object stage,
        Vec3d position,
        bool successful)
    {
        EmitDroplets(
            stage,
            position,
            successful ? 12 : 6,
            0.12f,
            new Vec3f(0f, 0.65f, 0f),
            successful ? 0.9f : 0.45f,
            0.55f,
            0.035f);

        if (successful)
        {
            EmitSteam(stage, position);
        }

        PlaySound(
            stage,
            "environment/mediumsplash",
            position,
            successful ? 0.45f : 0.25f,
            1.25f,
            20f);
    }

    private void PlaySound(
        object stage,
        string name,
        Vec3d position,
        float volume,
        float pitch,
        float range)
    {
        playMethod.Invoke(
            stage,
            new object[]
            {
                name,
                position,
                volume,
                pitch,
                range,
                0f,
                1f,
                false,
                0
            });
    }
}
