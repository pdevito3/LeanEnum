#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;

namespace LeanEnum;

/// <summary>
/// Receives the type arguments of a smart enum that is known only as a <see cref="Type"/>.
/// Use it with <see cref="SmartEnumType.Accept{TResult}"/> to create a closed generic type, for example a formatter,
/// without reflection.
/// </summary>
/// <typeparam name="TResult">The type of the result.</typeparam>
public interface ISmartEnumVisitor<out TResult>
{
    /// <summary>
    /// Called for a type that inherits from <see cref="SmartEnum{TEnum, TValue}"/>.
    /// </summary>
    /// <typeparam name="TEnum">The smart enum.</typeparam>
    /// <typeparam name="TValue">The type of its values.</typeparam>
    TResult Visit<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue>;

    /// <summary>
    /// Called for a type that inherits from <see cref="SmartFlagEnum{TEnum, TValue}"/>.
    /// </summary>
    /// <typeparam name="TEnum">The smart flag enum.</typeparam>
    /// <typeparam name="TValue">The type of its values.</typeparam>
    TResult VisitFlag<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartFlagEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue>;
}
