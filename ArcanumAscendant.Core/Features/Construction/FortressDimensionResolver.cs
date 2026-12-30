
using System;
using ArcanumAscendant.Features.SpellFramework.Parameters;

namespace ArcanumAscendant.Features.Construction;

public static class FortressDimensionResolver
{
    public static FortressDimensions Resolve(
        int originalRadius,
        int originalHeight,
        string? requestedRadius,
        ConstructionConfig config,
        string? requestedHeight = null,
        string? requestedThickness = null)
    {
        var radiusResult = IntegerSpellParameter.Resolve(
            requestedRadius,
            3,
            config.MaxFortressRadius);

        if (radiusResult.IsSpecified &&
            !radiusResult.IsValid)
        {
            return RejectParameter(
                radiusResult,
                "radius",
                3,
                config.MaxFortressRadius);
        }

        int radius = radiusResult.IsSpecified
            ? radiusResult.Value
            : FortressScaling.CalculateRadius(
                originalRadius,
                3,
                18,
                "fort",
                config);

        var heightResult = IntegerSpellParameter.Resolve(
            requestedHeight,
            3,
            config.MaxFortressHeight);

        if (heightResult.IsSpecified &&
            !heightResult.IsValid)
        {
            return RejectParameter(
                heightResult,
                "height",
                3,
                config.MaxFortressHeight);
        }

        int height;

        if (heightResult.IsSpecified)
        {
            height = heightResult.Value;
        }
        else
        {
            if (originalHeight < 1 ||
                originalHeight > 64)
            {
                return Reject(
                    "The calculated fortress height is invalid.");
            }

            height = Math.Min(
                originalHeight,
                config.MaxFortressHeight);
        }

        int thickness =
            FortressGeometry.DefaultWallThickness;

        int serverMaximum = Math.Min(
            config.MaxFortressWallThickness,
            FortressGeometry.MaximumWallThickness);

        var thicknessResult = IntegerSpellParameter.Resolve(
            requestedThickness,
            FortressGeometry.DefaultWallThickness,
            serverMaximum);

        if (thicknessResult.IsSpecified)
        {
            if (!thicknessResult.IsValid)
            {
                return RejectParameter(
                    thicknessResult,
                    "wall thickness",
                    FortressGeometry.DefaultWallThickness,
                    serverMaximum);
            }

            thickness = thicknessResult.Value;

            int radiusMaximum = radius - 1;

            if (thickness > radiusMaximum)
            {
                return Reject(
                    $"A fortress with a radius of {radius} blocks " +
                    $"cannot have walls thicker than " +
                    $"{radiusMaximum} blocks.");
            }
        }

        int blockCount = FortressGeometry.CountBlocks(
            radius,
            height,
            thickness);

        if (blockCount > config.MaxConstructionBlocks)
        {
            return new FortressDimensions(
                false,
                radius,
                height,
                blockCount,
                $"The fortress requires {blockCount:N0} blocks, " +
                $"exceeding the construction limit of " +
                $"{config.MaxConstructionBlocks:N0} blocks.",
                Thickness: thickness);
        }

        return new FortressDimensions(
            true,
            radius,
            height,
            blockCount,
            Thickness: thickness);
    }

    private static FortressDimensions RejectParameter(
        IntegerParameterResult result,
        string parameterName,
        int minimum,
        int maximum)
    {
        string unit = minimum == 1
            ? "block"
            : "blocks";

        string reason = result.Status switch
        {
            IntegerParameterStatus.Invalid =>
                $"The requested fortress {parameterName} is invalid.",

            IntegerParameterStatus.BelowMinimum =>
                $"The minimum fortress {parameterName} " +
                $"is {minimum} {unit}.",

            IntegerParameterStatus.AboveMaximum =>
                $"The requested {parameterName} of {result.Value} " +
                $"exceeds the server limit of {maximum}.",

            _ => throw new InvalidOperationException(
                $"Unexpected parameter status: {result.Status}")
        };

        return Reject(reason);
    }

    private static FortressDimensions Reject(string reason)
    {
        return new FortressDimensions(
            false,
            0,
            0,
            0,
            reason);
    }
}