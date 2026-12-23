using System;
using System.Diagnostics.CodeAnalysis;

namespace LeanEnum.MessagePack;

/// <summary>
/// Creates the formatter that writes the value of a smart enum.
/// </summary>
internal sealed class ValueFormatters : ISmartEnumVisitor<object>
{
    public static readonly ValueFormatters Instance = new ValueFormatters();

    private ValueFormatters()
    {
    }

    public object Visit<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue> =>
        new SmartEnumValueFormatter<TEnum, TValue>();

    public object VisitFlag<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartFlagEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue> =>
        new SmartFlagEnumValueFormatter<TEnum, TValue>();
}
