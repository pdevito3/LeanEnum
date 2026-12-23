using System;
using LeanEnum.Exceptions;

namespace LeanEnum
{
    static class ThrowHelper
    {
        public static void ThrowArgumentNullException(string paramName)
            => throw new ArgumentNullException(paramName);

        public static void ThrowArgumentNullOrEmptyException(string paramName)
            => throw new ArgumentException("Argument cannot be null or empty.", paramName);

        public static void ThrowNameNotFoundException<TEnum, TValue>(string name)
            where TEnum : ISmartEnum
            where TValue : IEquatable<TValue>, IComparable<TValue>
            => throw new SmartEnumNotFoundException($"No {typeof(TEnum).GetShortName()} with Name \"{name}\" found.");

        public static void ThrowValueNotFoundException<TEnum, TValue>(TValue value)
            where TEnum : ISmartEnum
            where TValue : IEquatable<TValue>, IComparable<TValue>
            => throw new SmartEnumNotFoundException($"No {typeof(TEnum).GetShortName()} with Value {value} found.");

        public static void ThrowContainsNegativeValueException<TEnum, TValue>()
            where TEnum : ISmartEnum
            where TValue : IEquatable<TValue>, IComparable<TValue>
        => throw new SmartFlagEnumContainsNegativeValueException($"The {typeof(TEnum).GetShortName()} contains negative values other than (-1).");

        public static void ThrowInvalidValueCastException<TEnum, TValue>(TValue value)
            where TEnum : ISmartEnum
            where TValue : IEquatable<TValue>, IComparable<TValue>
        => throw new InvalidFlagEnumValueParseException($"The value: {value} input to {typeof(TEnum).GetShortName()} could not be parsed into an integer value.");

        public static void ThrowNegativeValueArgumentException<TEnum, TValue>(TValue value)
            where TEnum : ISmartEnum
            where TValue : IEquatable<TValue>, IComparable<TValue>
        => throw new NegativeValueArgumentException($"The value: {value} input to {typeof(TEnum).GetShortName()} was a negative number other than (-1).");
        public static void ThrowNegativeValueArgumentException<TEnum, TValue>(int value)
            where TEnum : ISmartEnum
            where TValue : IEquatable<TValue>, IComparable<TValue>
            => throw new NegativeValueArgumentException($"The value: {value} input to {typeof(TEnum).GetShortName()} was a negative number other than (-1).");

        public static void ThrowDoesNotContainPowerOfTwoValuesException<TEnum, TValue>()
            where TEnum : ISmartEnum
            where TValue : IEquatable<TValue>, IComparable<TValue>
        => throw new SmartFlagEnumDoesNotContainPowerOfTwoValuesException($"the {typeof(TEnum).GetShortName()} does not contain consecutive power of two values.");
    }
}
