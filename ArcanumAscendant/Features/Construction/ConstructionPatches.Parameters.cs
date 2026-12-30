using System;

namespace ArcanumAscendant.Features.Construction;

public static partial class ConstructionPatches
{
    private const string RadiusDial =
        "ascendant_radius";

    private const string HeightDial =
        "ascendant_height";

    private const string ThicknessDial =
        "ascendant_thickness";

    private static bool IsFortressWeave(object weave)
    {
        ArgumentNullException.ThrowIfNull(weave);

        return planGetter!.Invoke(weave, null)
            as string == "fort";
    }

    private static string? ReadConstructionDial(
        object weave,
        string dialName)
    {
        return dialGetter!.Invoke(
            weave,
            new object[] { dialName })
            as string;
    }

    private static FortressConstructionParameters
        ReadFortressParameters(object weave)
    {
        ArgumentNullException.ThrowIfNull(weave);

        float level = Convert.ToSingle(
            levelGetter!.Invoke(weave, null));

        float size = Convert.ToSingle(
            sizeGetter!.Invoke(weave, null));

        return new FortressConstructionParameters(
            level,
            size,
            ReadConstructionDial(weave, RadiusDial),
            ReadConstructionDial(weave, HeightDial),
            ReadConstructionDial(weave, ThicknessDial));
    }
}