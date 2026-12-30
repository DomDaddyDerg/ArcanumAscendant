namespace ArcanumAscendant.Features.SpellFramework.Parameters;

internal readonly record struct IntegerParameterResult(
    IntegerParameterStatus Status,
    int Value = 0)
{
    public bool IsValid =>
        Status == IntegerParameterStatus.Valid;

    public bool IsSpecified =>
        Status != IntegerParameterStatus.Unspecified;
}