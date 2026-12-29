
namespace ArcanumAscendant.Features.Construction;

public sealed record FortressDimensions(
    bool Allowed,
    int Radius,
    int Height,
    int BlockCount,
    string? RejectionReason = null,
    int Thickness = FortressGeometry.DefaultWallThickness);
