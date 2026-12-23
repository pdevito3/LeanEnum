using System;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace LeanEnum.EFCore
{
    /// <summary>
    /// Stores the value of a smart enum in the database.
    /// </summary>
    /// <typeparam name="TEnum">The smart enum type.</typeparam>
    /// <typeparam name="TValue">The type of the smart enum value.</typeparam>
    public class SmartEnumConverter<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue> : ValueConverter<TEnum, TValue>
        where TEnum : SmartEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue>
    {
        /// <summary>
        /// Gets the smart enum member with the specified value.
        /// </summary>
        /// <param name="value">The value from the database.</param>
        /// <returns>The member with the value <paramref name="value"/>.</returns>
        /// <exception cref="SmartEnumNotFoundException">No member has the value <paramref name="value"/>.</exception>
        public static TEnum GetFromValue(TValue value) => SmartEnum<TEnum, TValue>.FromValue(value);

        /// <summary>
        /// Initializes a new instance of the <see cref="SmartEnumConverter{TEnum, TValue}"/> class.
        /// </summary>
        public SmartEnumConverter() : base(item => item.Value, key => GetFromValue(key), null)
        {
        }
    }
}
