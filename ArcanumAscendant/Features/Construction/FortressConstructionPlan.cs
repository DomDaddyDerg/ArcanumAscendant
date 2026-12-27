namespace ArcanumAscendant.Features.Construction;

public sealed record FortressConstructionPlan(
    bool Allowed,
    int Radius,
    int Height,
    int BlockCount,
    double OriginalManaCost,
    double RequiredManaCost,
    string? RejectionReason = null)
{
    public double AdditionalManaCost =>
        Allowed
            ? RequiredManaCost - OriginalManaCost
            : 0.0;
}