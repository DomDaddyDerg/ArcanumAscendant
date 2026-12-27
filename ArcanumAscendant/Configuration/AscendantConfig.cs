using ArcanumAscendant.Features.Construction;

namespace ArcanumAscendant.Configuration;

public sealed class AscendantConfig
{
    public ConstructionConfig Construction { get; set; } = new();

    public void Validate()
    {
        Construction ??= new ConstructionConfig();

        Construction.Validate();
    }
}