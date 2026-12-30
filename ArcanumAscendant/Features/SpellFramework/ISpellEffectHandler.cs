
namespace ArcanumAscendant.Features.SpellFramework;

internal interface ISpellEffectHandler
{
    string EffectId { get; }

    void Execute(SpellExecutionContext context);
}
