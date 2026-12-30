namespace ArcanumAscendant.Features.Construction;

internal sealed record FortressConstructionParameters(
    float Level,
    float Size,
    string? RequestedRadius,
    string? RequestedHeight,
    string? RequestedThickness);