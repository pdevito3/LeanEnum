#nullable enable
using System;

namespace LeanEnum;

/// <summary>
/// Converts the values of flag enums to integers.
/// </summary>
/// <remarks>
/// The JIT compiles each <c>typeof(TValue)</c> check to a constant, so a known value type needs no box and no string.
/// </remarks>
internal static class FlagValue
{
    public static bool TryParse<TValue>(TValue value, out int number)
    {
        if (typeof(TValue) == typeof(int))
        {
            number = (int)(object)value!;
            return true;
        }

        if (typeof(TValue) == typeof(byte))
        {
            number = (byte)(object)value!;
            return true;
        }

        if (typeof(TValue) == typeof(short))
        {
            number = (short)(object)value!;
            return true;
        }

        if (typeof(TValue) == typeof(long))
        {
            var wide = (long)(object)value!;
            number = unchecked((int)wide);
            return number == wide;
        }

        return int.TryParse(value!.ToString(), out number);
    }

    public static int Parse<TValue>(TValue value) =>
        TryParse(value, out var number) ? number : int.Parse(value!.ToString()!);

    /// <summary>
    /// Gets the <c>MaxValue</c> constant of a built-in number type. As input to a flag enum, it means "all flags".
    /// </summary>
    /// <exception cref="NotSupportedException"><typeparamref name="TValue"/> is another type.</exception>
    public static TValue GetMax<TValue>()
    {
        object max;
        if (typeof(TValue) == typeof(int))
            max = int.MaxValue;
        else if (typeof(TValue) == typeof(byte))
            max = byte.MaxValue;
        else if (typeof(TValue) == typeof(sbyte))
            max = sbyte.MaxValue;
        else if (typeof(TValue) == typeof(short))
            max = short.MaxValue;
        else if (typeof(TValue) == typeof(ushort))
            max = ushort.MaxValue;
        else if (typeof(TValue) == typeof(uint))
            max = uint.MaxValue;
        else if (typeof(TValue) == typeof(long))
            max = long.MaxValue;
        else if (typeof(TValue) == typeof(ulong))
            max = ulong.MaxValue;
        else if (typeof(TValue) == typeof(char))
            max = char.MaxValue;
        else if (typeof(TValue) == typeof(float))
            max = float.MaxValue;
        else if (typeof(TValue) == typeof(double))
            max = double.MaxValue;
        else if (typeof(TValue) == typeof(decimal))
            max = decimal.MaxValue;
        else
            throw new NotSupportedException(typeof(TValue).GetShortName());

        return (TValue)max;
    }
}
