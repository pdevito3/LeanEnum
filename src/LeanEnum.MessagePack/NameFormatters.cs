using System;
using System.Diagnostics.CodeAnalysis;

namespace LeanEnum.MessagePack;

/// <summary>
/// Creates the formatter that writes the name of a smart enum.
/// </summary>
internal sealed class NameFormatters : ISmartEnumVisitor<object>
{
    public static readonly NameFormatters Instance = new NameFormatters();

    private NameFormatters()
    {
    }

    public object Visit<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue> =>
        new SmartEnumNameFormatter<TEnum, TValue>();

    public object VisitFlag<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartFlagEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue> =>
        new SmartFlagEnumNameFormatter<TEnum, TValue>();
}
