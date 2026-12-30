
using System;
using System.Reflection;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class NativeAnimationActor
{
    private readonly object actor;

    private readonly FieldInfo ageField;
    private readonly FieldInfo deltaTimeField;
    private readonly FieldInfo progressField;
    private readonly FieldInfo deadField;

    internal NativeAnimationActor(
        object actor,
        FieldInfo ageField,
        FieldInfo deltaTimeField,
        FieldInfo progressField,
        FieldInfo deadField)
    {
        this.actor = actor;
        this.ageField = ageField;
        this.deltaTimeField = deltaTimeField;
        this.progressField = progressField;
        this.deadField = deadField;
    }

    public float Age =>
        (float)ageField.GetValue(actor)!;

    public float DeltaTime =>
        (float)deltaTimeField.GetValue(actor)!;

    public float Progress =>
        (float)progressField.GetValue(actor)!;

    public bool IsDead =>
        (bool)deadField.GetValue(actor)!;

    public void Stop()
    {
        deadField.SetValue(actor, true);
    }
}
