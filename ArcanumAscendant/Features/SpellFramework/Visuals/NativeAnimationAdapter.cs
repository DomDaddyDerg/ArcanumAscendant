
using System;
using System.Linq.Expressions;
using System.Reflection;
using ArcanumAscendant.Infrastructure.Reflection;
using HarmonyLib;

namespace ArcanumAscendant.Features.SpellFramework.Visuals;

internal sealed class NativeAnimationAdapter
{
    private readonly Type actorType;
    private readonly Type callbackType;

    private readonly MethodInfo addMethod;

    private readonly FieldInfo ageField;
    private readonly FieldInfo deltaTimeField;
    private readonly FieldInfo progressField;
    private readonly FieldInfo deadField;

    private readonly Func<
        Action<object>,
        Delegate> callbackFactory;

    public NativeAnimationAdapter()
    {
        Type stageType =
            NativeReflection.RequireType("Epic.Stage");

        actorType =
            AccessTools.Inner(stageType, "Actor")
            ?? throw new TypeLoadException(
                "Epic.Stage.Actor");

        callbackType =
            typeof(Action<>).MakeGenericType(actorType);

        addMethod = NativeReflection.RequireMethod(
            stageType,
            "Add",
            actorType,
            false,
            typeof(float),
            callbackType,
            typeof(float));

        ageField = NativeReflection.RequireField(
            actorType,
            "Age",
            typeof(float));

        deltaTimeField = NativeReflection.RequireField(
            actorType,
            "Dt",
            typeof(float));

        progressField = NativeReflection.RequireField(
            actorType,
            "U",
            typeof(float));

        deadField = NativeReflection.RequireField(
            actorType,
            "Dead",
            typeof(bool));

        callbackFactory = CreateCallbackFactory();
    }

    public NativeAnimationActor Add(
        object stage,
        float lifetime,
        Action<NativeAnimationActor> update,
        float delay = 0f)
    {
        ArgumentNullException.ThrowIfNull(stage);
        ArgumentNullException.ThrowIfNull(update);

        if (!float.IsFinite(lifetime) ||
            lifetime <= 0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lifetime));
        }

        if (!float.IsFinite(delay) ||
            delay < 0f)
        {
            throw new ArgumentOutOfRangeException(
                nameof(delay));
        }

        NativeAnimationActor? wrapper = null;

        Action<object> callback = nativeActor =>
        {
            wrapper ??= Wrap(nativeActor);

            if (wrapper.IsDead)
            {
                return;
            }

            update(wrapper);
        };

        Delegate nativeCallback =
            callbackFactory(callback);

        object actor = addMethod.Invoke(
            stage,
            new object[]
            {
                lifetime,
                nativeCallback,
                delay
            })
            ?? throw new InvalidOperationException(
                "Native animation actor was not created.");

        wrapper ??= Wrap(actor);

        return wrapper;
    }

    private NativeAnimationActor Wrap(object actor)
    {
        return new NativeAnimationActor(
            actor,
            ageField,
            deltaTimeField,
            progressField,
            deadField);
    }

    private Func<Action<object>, Delegate>
        CreateCallbackFactory()
    {
        ParameterExpression callback =
            Expression.Parameter(
                typeof(Action<object>),
                "callback");

        ParameterExpression actor =
            Expression.Parameter(
                actorType,
                "actor");

        InvocationExpression invoke =
            Expression.Invoke(
                callback,
                Expression.Convert(
                    actor,
                    typeof(object)));

        LambdaExpression nativeLambda =
            Expression.Lambda(
                callbackType,
                invoke,
                actor);

        return Expression.Lambda<
            Func<Action<object>, Delegate>>(
                Expression.Convert(
                    nativeLambda,
                    typeof(Delegate)),
                callback)
            .Compile();
    }
}
