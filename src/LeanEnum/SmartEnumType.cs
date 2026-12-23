#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace LeanEnum;

/// <summary>
/// Describes a smart enum that is known only as a <see cref="Type"/>.
/// </summary>
public abstract class SmartEnumType
{
    /// <summary>
    /// <c>NonPublicConstructorsWithInherited</c>, which .NET 8 does not define. It keeps the static constructors of the
    /// type and of its base types. The Native AOT compiler of .NET 9 keeps only those of the type itself.
    /// </summary>
    internal const DynamicallyAccessedMemberTypes StaticConstructors = (DynamicallyAccessedMemberTypes)0x4004;

    // The keys are weak, so that this table does not keep a collectible assembly alive.
    private static readonly ConditionalWeakTable<Type, SmartEnumType> Registered = new();

    private protected SmartEnumType(Type enumType, Type valueType, bool isFlag)
    {
        EnumType = enumType;
        ValueType = valueType;
        IsFlag = isFlag;
        Registered.Add(enumType, this);
    }

    /// <summary>
    /// Gets the smart enum, which is the <c>TEnum</c> type argument of its base type.
    /// </summary>
    public Type EnumType { get; }

    /// <summary>
    /// Gets the type of the values, which is the <c>TValue</c> type argument of the base type.
    /// </summary>
    public Type ValueType { get; }

    /// <summary>
    /// Gets whether the type is a <see cref="SmartFlagEnum{TEnum, TValue}"/>.
    /// </summary>
    public bool IsFlag { get; }

    /// <summary>
    /// Gets the members in the order of the <c>List</c> property.
    /// </summary>
    public abstract IReadOnlyList<ISmartEnum> Members { get; }

    /// <summary>
    /// Gets the names of the members in the order of the <c>List</c> property.
    /// </summary>
    public abstract IReadOnlyList<string> Names { get; }

    /// <summary>
    /// Calls the method of <paramref name="visitor"/> that matches the kind of smart enum, with its type arguments.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="visitor">The visitor to call.</param>
    /// <returns>The result of the visitor.</returns>
    public abstract TResult Accept<TResult>(ISmartEnumVisitor<TResult> visitor);

    /// <summary>
    /// Gets the description of a smart enum.
    /// </summary>
    /// <param name="type">
    /// A type that inherits from <see cref="SmartEnum{TEnum, TValue}"/> or <see cref="SmartFlagEnum{TEnum, TValue}"/>,
    /// directly or indirectly. It can be abstract.
    /// </param>
    /// <param name="smartEnumType">The description, or <c>null</c> if the method returns <c>false</c>.</param>
    /// <returns><c>false</c> if the type is <c>null</c>, an open generic type, or not a smart enum.</returns>
    [UnconditionalSuppressMessage("Trimming", "IL2059", Justification =
        "The annotation of the parameter keeps the static constructors of the type and of its base types.")]
    public static bool TryGet(
        [DynamicallyAccessedMembers(StaticConstructors)] Type? type,
        [NotNullWhen(true)] out SmartEnumType? smartEnumType)
    {
        smartEnumType = null;
        if (type is null || type.ContainsGenericParameters)
            return false;

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (!current.IsGenericType)
                continue;

            var definition = current.GetGenericTypeDefinition();
            if (definition != typeof(SmartEnum<,>) && definition != typeof(SmartFlagEnum<,>))
                continue;

            RuntimeHelpers.RunClassConstructor(current.TypeHandle);
            return Registered.TryGetValue(current.GenericTypeArguments[0], out smartEnumType);
        }

        return false;
    }
}
