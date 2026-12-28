using System;

namespace ArcanumAscendant.Features.Construction;

public sealed record FortressConstructionApproval(
    string PlayerUid,
    float Level,
    float Size,
    string? RequestedRadius,
    FortressConstructionPlan Plan)
{
    public bool Matches(
        string playerUid,
        float level,
        float size,
        string? requestedRadius)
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
                StringComparison.Ordinal);
    }
}
