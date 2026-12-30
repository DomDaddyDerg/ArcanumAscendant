using System;
using System.Reflection;
using HarmonyLib;

namespace ArcanumAscendant.Infrastructure.Reflection;

internal static class NativeReflection
{
    public static Type RequireType(string name)
    {
        return AccessTools.TypeByName(name)
            ?? throw new TypeLoadException(name);
    }

    public static MethodInfo RequireMethod(
        Type declaringType,
        string name,
        Type returnType,
        bool isStatic,
        params Type[] parameterTypes)
    {
        MethodInfo method = AccessTools.Method(
            declaringType,
            name,
            parameterTypes)
            ?? throw new MissingMethodException(
                declaringType.FullName,
                name);

        if (method.ReturnType != returnType ||
            method.IsStatic != isStatic)
        {
            throw new InvalidOperationException(
                $"Unexpected native method signature: " +
                $"{declaringType.FullName}.{name}");
        }

        return method;
    }

    public static FieldInfo RequireField(
        Type declaringType,
        string name,
        Type expectedType,
        bool isStatic = false)
    {
        FieldInfo field = AccessTools.Field(
            declaringType,
            name)
            ?? throw new MissingFieldException(
                declaringType.FullName,
                name);

        if (field.FieldType != expectedType ||
            field.IsStatic != isStatic)
        {
            throw new InvalidOperationException(
                $"Unexpected native field signature: " +
                $"{declaringType.FullName}.{name}");
        }

        return field;
    }
    public static PropertyInfo RequireProperty(
    Type declaringType,
    string name,
    Type expectedType,
    bool isStatic = false)
    {
        PropertyInfo property = AccessTools.Property(
            declaringType,
            name)
            ?? throw new MissingMemberException(
                declaringType.FullName,
                name);

        MethodInfo? getter = property.GetGetMethod(true);

        if (property.PropertyType != expectedType ||
            getter is null ||
            getter.IsStatic != isStatic)
        {
            throw new InvalidOperationException(
                $"Unexpected native property signature: " +
                $"{declaringType.FullName}.{name}");
        }

        return property;
    }
}