
using System;

namespace ArcanumAscendant.Features.Construction;

public sealed record FortressConstructionApproval(
    string PlayerUid,
    float Level,
    float Size,
    string? RequestedRadius,
    FortressConstructionPlan Plan,
    string? RequestedHeight = null,
    string? RequestedThickness = null)
{
    public bool Matches(
        string playerUid,
        float level,
        float size,
        string? requestedRadius,
        string? requestedHeight = null,
        string? requestedThickness = null)
    {
        return Plan.Allowed
            && string.Equals(
                PlayerUid,
                playerUid,
                StringComparison.Ordinal)
            && Level.Equals(level)
            && Size.Equals(size)
            && string.Equals(
                RequestedRadius ?? string.Empty,
                requestedRadius ?? string.Empty,
                StringComparison.Ordinal)
            && string.Equals(
                RequestedHeight ?? string.Empty,
                requestedHeight ?? string.Empty,
                StringComparison.Ordinal)
            && string.Equals(
                RequestedThickness ?? string.Empty,
                requestedThickness ?? string.Empty,
                StringComparison.Ordinal);
    }
}
