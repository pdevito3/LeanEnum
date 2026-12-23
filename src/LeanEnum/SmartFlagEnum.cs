using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using LeanEnum.Core;

namespace LeanEnum
{
    /// <summary>
    /// A base type to use for creating smart enums with inner value of type <see cref="int"/>.
    /// </summary>
    /// <typeparam name="TEnum">The type that is inheriting from this class</typeparam>.
    /// <remarks></remarks>
    public abstract class SmartFlagEnum<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum> :
        SmartFlagEnum<TEnum, int>
        where TEnum : SmartFlagEnum<TEnum, int>
    {
        /// <summary>
        ///
        /// </summary>
        /// <param name="name"></param>
        /// <param name="value"></param>
        protected SmartFlagEnum(string name, int value) :
            base(name, value)
        {
        }
    }

    /// <summary>
    /// A base type to use for creating smart enums.
    /// </summary>
    /// <typeparam name="TEnum">The type that is inheriting from this class.</typeparam>
    /// <typeparam name="TValue">The type of the inner value.</typeparam>
    /// <remarks></remarks>
    public abstract class SmartFlagEnum<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue> :
        ISmartEnum,
        IEquatable<SmartFlagEnum<TEnum, TValue>>,
        IComparable<SmartFlagEnum<TEnum, TValue>>
        where TEnum : SmartFlagEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue>
    {
        private static readonly SmartFlagEnumTable<TEnum, TValue> Table = new SmartFlagEnumTable<TEnum, TValue>();

        /// <summary>
        /// Gets a collection containing all the instances of <see cref="SmartFlagEnum{TEnum, TValue}"/>.
        /// </summary>
        /// <value>A <see cref="IReadOnlyCollection{TEnum}"/> containing all the instances of <see cref="SmartFlagEnum{TEnum, TValue}"/>.</value>
        /// <remarks>
        /// Contains the instances that the static constructor of <typeparamref name="TEnum"/> creates, in the order of their values.
        /// </remarks>
        public static IReadOnlyCollection<TEnum> List => Table.List;

        private readonly string _name;
        private readonly TValue _value;

        /// <summary>
        /// Gets the names.
        /// </summary>
        /// <value>A <see cref="String"/> that is the names of the <see cref="SmartFlagEnum{TEnum, TValue}"/>.</value>
        public string Name =>
            _name;

        /// <summary>
        /// Gets the value.
        /// </summary>
        /// <value>A <typeparamref names="TValue"/> that is the value of the <see cref="SmartFlagEnum{TEnum, TValue}"/>.</value>
        public TValue Value =>
            _value;

        /// <summary>
        /// Gets whether the <c>FromValue</c> methods accept values below -1. The default is <c>false</c>.
        /// </summary>
        /// <remarks>
        /// The library reads this property from one item, so return the same result for all items.
        /// </remarks>
        protected internal virtual bool AllowNegativeInputValues =>
            false;

        /// <summary>
        /// Gets whether the values can be something other than consecutive powers of two. The default is <c>false</c>.
        /// </summary>
        /// <remarks>
        /// The library reads this property from one item, so return the same result for all items.
        /// </remarks>
        protected internal virtual bool AllowUnsafeFlagEnumValues =>
            false;

        /// <summary>
        ///
        /// </summary>
        /// <param name="name"></param>
        /// <param name="value"></param>
        protected SmartFlagEnum(string name, TValue value)
        {
            if (String.IsNullOrEmpty(name))
                ThrowHelper.ThrowArgumentNullOrEmptyException(nameof(name));
            if (value is null)
                ThrowHelper.ThrowArgumentNullException(nameof(value));

            _name = name;
            _value = value;
            Table.Record(this);
        }

        /// <summary>
        /// Creates an instance that is not a member, for example a configured copy of a member.
        /// </summary>
        /// <remarks>
        /// The method completes the list of members before it calls <paramref name="factory"/>. Because of this, do not
        /// call it from a static initializer of <typeparamref name="TEnum"/> that runs before the last member exists.
        /// </remarks>
        /// <param name="factory">Creates the instance.</param>
        /// <returns>The instance that <paramref name="factory"/> returns. Lookups do not find it.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="factory"/> is <c>null</c>.</exception>
        protected static TEnum CreateNonMember(Func<TEnum> factory)
        {
            if (factory is null)
                ThrowHelper.ThrowArgumentNullException(nameof(factory));

            // An instance that is created after the first lookup is not recorded.
            _ = Table.SortedMembers;
            return factory();
        }

        /// <summary>
        /// Gets the items associated with the specified names.
        /// </summary>
        /// <param name="names">The names of the item/s to get.</param>
        /// <param name="ignoreCase"><c>true</c> to ignore case during the comparison; otherwise, <c>false</c>.</param>
        /// <param name="deserialize"></param>
        /// <returns>
        /// The items associated with the specified <paramref name="names"/>.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref name="names"/> is <c>null</c>.</exception>
        /// <exception cref="SmartEnumNotFoundException"><paramref name="names"/> does not exist.</exception>
        public static IEnumerable<TEnum> FromName(string names, bool ignoreCase = false, bool deserialize = false)
        {
            if (String.IsNullOrEmpty(names))
                ThrowHelper.ThrowArgumentNullOrEmptyException(nameof(names));

            if (!(ignoreCase ? Table.ByNameIgnoreCase : Table.ByName).TryGetFlagEnumValuesByName<TEnum, TValue>(names, out var result))
                ThrowHelper.ThrowNameNotFoundException<TEnum, TValue>(names);

            return result;
        }

        /// <summary>
        /// Gets the items associated with the specified <paramref name="names"/>.
        /// </summary>
        /// <param name="names">The names of the item/s to get.</param>
        /// <param name="result">
        /// When this method returns, contains the item associated with the specified names, if the key is found;
        /// otherwise, <c>null</c>. This parameter is passed uninitialized.</param>
        /// <returns>
        /// <c>true</c> if the <see cref="SmartFlagEnum{TEnum, TValue}"/> contains an item with the specified names; otherwise, <c>false</c>.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref names="names"/> is <c>null</c>.</exception>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryFromName(string names, out IEnumerable<TEnum> result) =>
            TryFromName(names, false, out result);

        /// <summary>
        /// Gets the items associated with the specified <paramref name="names"/>.
        /// </summary>
        /// <param name="names">The names of the item/s to get.</param>
        /// <param name="ignoreCase"><c>true</c> to ignore case during the comparison; otherwise, <c>false</c>.</param>
        /// <param name="result">
        /// When this method returns, contains the items associated with the specified names, if any names are found;
        /// otherwise, <c>null</c>. This parameter is passed uninitialized.</param>
        /// <returns>
        /// <c>true</c> if the <see cref="SmartFlagEnum{TEnum, TValue}"/> contains an item with the specified names; otherwise, <c>false</c>.
        /// </returns>
        /// <exception cref="ArgumentException"><paramref names="names"/> is <c>null</c>.</exception>
        public static bool TryFromName(string names, bool ignoreCase, out IEnumerable<TEnum> result)
        {
            if (String.IsNullOrEmpty(names))
                ThrowHelper.ThrowArgumentNullOrEmptyException(nameof(names));

            return (ignoreCase ? Table.ByNameIgnoreCase : Table.ByName).TryGetFlagEnumValuesByName<TEnum, TValue>(names, out result);
        }

        /// <summary>
        /// Gets an <see cref="IEnumerable{TEnum}"/> associated with the specified <paramref name="value"/>.
        /// </summary>
        /// <param name="value">The value of the item/s to get.</param>
        /// <returns>
        /// An <see cref="IEnumerable{TEnum}"/> containing the item/s found.
        /// </returns>
        /// <exception cref="SmartEnumNotFoundException"><paramref name="value"/> does not exist.</exception>
        [SuppressMessage("Minor Code Smell", "S4136:Method overloads should be grouped together", Justification = "<Pending>")]
        public static IEnumerable<TEnum> FromValue(TValue value)
        {
            if (value is null)
                ThrowHelper.ThrowArgumentNullException(nameof(value));

            if (!FlagValue.TryParse(value, out var number))
                ThrowHelper.ThrowInvalidValueCastException<TEnum, TValue>(value);

            var result = Table.Find(value, number);
            if (result is null)
                ThrowHelper.ThrowValueNotFoundException<TEnum, TValue>(value);

            return result;
        }

        /// <summary>
        /// Attempts to retrieve a single <see cref="SmartFlagEnum{TEnum}"/> by value.  (Bypasses all Flag behaviour)
        /// </summary>
        /// <exception cref="SmartEnumNotFoundException"><paramref name="value"/> does not exist.</exception>
        /// <param name="value"></param>
        /// <returns></returns>
        public static TEnum DeserializeValue(TValue value)
        {
            var members = Table.SortedMembers;
            for (var i = 0; i < members.Length; i++)
            {
                if (members[i].Value.Equals(value))
                    return members[i];
            }

            ThrowHelper.ThrowValueNotFoundException<TEnum, TValue>(value);
            return null;
        }

        /// <summary>
        /// Gets an <see cref="IEnumerable{TEnum}"/> associated with the specified <paramref name="value"/>.
        /// </summary>
        /// <param name="value">The value of the item/s to get.</param>
        /// <param name="defaultValue">The value to return when no items found.</param>
        /// <returns>
        /// An <see cref="IEnumerable{TEnum}"/> containing the item/s found.
        /// If the specified value is not found, returns <paramref name="defaultValue"/>.
        /// </returns>
        /// <seealso cref="SmartFlagEnum{TEnum, TValue}.FromValue(TValue)"/>
        public static IEnumerable<TEnum> FromValue(TValue value, IEnumerable<TEnum> defaultValue)
        {
            if (value is null)
                ThrowHelper.ThrowArgumentNullException(nameof(value));

            return !TryFromValue(value, out var result) ? defaultValue : result;
        }

        /// <summary>
        /// Gets an <see cref="IEnumerable{TEnum}"/> associated with the specified <paramref name="value"/>.
        /// </summary>
        /// <param name="value">The value of the item/s to get.</param>
        /// <param name="result">
        /// When this method returns, contains the IEnumerable of item/s associated with the specified value, if any value is found;
        /// otherwise, <c>null</c>. This parameter is passed uninitialized.</param>
        /// <returns>
        /// <c>true</c> if the <see cref="SmartFlagEnum{TEnum, TValue}"/> contains any items with the specified names; otherwise, <c>false</c>.
        /// </returns>
        /// <seealso cref="SmartFlagEnum{TEnum, TValue}.FromValue(TValue)"/>
        public static bool TryFromValue(TValue value, out IEnumerable<TEnum> result)
        {
            result = value is not null && FlagValue.TryParse(value, out var number)
                ? Table.Find(value, number)
                : null;
            return result is not null;
        }

        /// <summary>
        /// Returns a <see cref="string"/> representation of a given <paramref name="value"/> as a series of comma delineated enum names.
        /// </summary>
        /// <param name="value">The value of the item/s to get.</param>
        /// <returns>A comma delineated series of enum names as a <see cref="string"/></returns>
        public static string FromValueToString(TValue value)
        {
            if (!TryFromValueToString(value, out var result))
                ThrowHelper.ThrowValueNotFoundException<TEnum, TValue>(value);

            return result;
        }

        /// <summary>
        /// Returns a <see cref="string"/> representation of a given <paramref name="value"/> as a series of comma delineated enum names.
        /// </summary>
        /// <param name="value">The value of the item/s to get.</param>
        /// <param name="result">
        /// When this method returns, contains the string representation associated with the specified value, if any value is found;
        /// otherwise, returns null.</param>
        /// <returns>A comma delineated series of enum names as a <see cref="string"/></returns>
        public static bool TryFromValueToString(TValue value, out string result)
        {
            result = TryFromValue(value, out var items) ? string.Join(", ", items.Select(item => item.Name)) : null;
            return result is not null;
        }

        /// <summary>
        /// Returns the _name of the <see cref="SmartFlagEnum{TEnum, TValue}"/>.
        /// </summary>
        /// <returns></returns>
        public override string ToString() =>
            _name;

        /// <summary>
        /// Returns the GetHashCode of the value
        /// </summary>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode() =>
            _value.GetHashCode();

        /// <summary>
        ///
        /// </summary>
        /// <param names="obj"></param>
        /// <returns></returns>
        public override bool Equals(object obj) =>
            (obj is SmartFlagEnum<TEnum, TValue> other) && Equals(other);

        /// <summary>
        /// Returns a value indicating whether this instance is equal to a specified <see cref="SmartFlagEnum{TEnum, TValue}"/> value.
        /// </summary>
        /// <param name="other">An <see cref="SmartFlagEnum{TEnum, TValue}"/> value to compare to this instance.</param>
        /// <returns><c>true</c> if <paramref name="other"/> has the same value as this instance; otherwise, <c>false</c>.</returns>
        public virtual bool Equals(SmartFlagEnum<TEnum, TValue> other)
        {
            // check if same instance
            if (Object.ReferenceEquals(this, other))
                return true;

            // it's not same instance so
            // check if it's not null and is same value
            if (other is null)
                return false;

            return _value.Equals(other._value);
        }

        /// <summary>
        /// When this instance is one of the specified <see cref="SmartFlagEnum{TEnum, TValue}"/> parameters.
        /// Execute the action in the subsequent call to Then().
        /// </summary>
        /// <param name="smartFlagEnumWhen">A collection of <see cref="SmartFlagEnum{TEnum, TValue}"/> values to compare to this instance.</param>
        /// <returns>A executor object to execute a supplied action.</returns>
        public SmartEnumThen<TEnum, TValue> When(SmartFlagEnum<TEnum, TValue> smartFlagEnumWhen) =>
            new SmartEnumThen<TEnum, TValue>(this.Equals(smartFlagEnumWhen), false, this);

        /// <summary>
        /// When this instance is one of the specified <see cref="SmartFlagEnum{TEnum, TValue}"/> parameters.
        /// Execute the action in the subsequent call to Then().
        /// </summary>
        /// <param name="smartEnums">A collection of <see cref="SmartFlagEnum{TEnum, TValue}"/> values to compare to this instance.</param>
        /// <returns>A executor object to execute a supplied action.</returns>
        public SmartEnumThen<TEnum, TValue> When(params SmartFlagEnum<TEnum, TValue>[] smartEnums) =>
            new SmartEnumThen<TEnum, TValue>(Array.IndexOf(smartEnums, this) >= 0, false, this);

        /// <summary>
        /// When this instance is one of the specified <see cref="SmartFlagEnum{TEnum, TValue}"/> parameters.
        /// Execute the action in the subsequent call to Then().
        /// </summary>
        /// <param name="smartEnums">A collection of <see cref="SmartFlagEnum{TEnum, TValue}"/> values to compare to this instance.</param>
        /// <returns>A executor object to execute a supplied action.</returns>
        public SmartEnumThen<TEnum, TValue> When(IEnumerable<SmartFlagEnum<TEnum, TValue>> smartEnums) =>
            new SmartEnumThen<TEnum, TValue>(smartEnums.Contains(this), false, this);

        /// <summary>
        ///
        /// </summary>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <returns></returns>
        public static bool operator ==(SmartFlagEnum<TEnum, TValue> left, SmartFlagEnum<TEnum, TValue> right)
        {
            // Handle null on left side
            if (left is null)
                return right is null; // null == null = true

            // Equals handles null on right side
            return left.Equals(right);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(SmartFlagEnum<TEnum, TValue> left, SmartFlagEnum<TEnum, TValue> right) =>
            !(left == right);

        /// <summary>
        /// Compares this instance to a specified <see cref="SmartFlagEnum{TEnum, TValue}"/> and returns an indication of their relative values.
        /// </summary>
        /// <param name="other">An <see cref="SmartFlagEnum{TEnum, TValue}"/> value to compare to this instance.</param>
        /// <returns>A signed number indicating the relative values of this instance and <paramref name="other"/>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual int CompareTo(SmartFlagEnum<TEnum, TValue> other) =>
            _value.CompareTo(other._value);

        /// <summary>
        ///
        /// </summary>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <(SmartFlagEnum<TEnum, TValue> left, SmartFlagEnum<TEnum, TValue> right) =>
            left.CompareTo(right) < 0;

        /// <summary>
        ///
        /// </summary>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator <=(SmartFlagEnum<TEnum, TValue> left, SmartFlagEnum<TEnum, TValue> right) =>
            left.CompareTo(right) <= 0;

        /// <summary>
        ///
        /// </summary>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >(SmartFlagEnum<TEnum, TValue> left, SmartFlagEnum<TEnum, TValue> right) =>
            left.CompareTo(right) > 0;

        /// <summary>
        ///
        /// </summary>
        /// <param name="left"></param>
        /// <param name="right"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator >=(SmartFlagEnum<TEnum, TValue> left, SmartFlagEnum<TEnum, TValue> right) =>
            left.CompareTo(right) >= 0;

        /// <summary>
        ///
        /// </summary>
        /// <param name="smartFlagEnum"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator TValue(SmartFlagEnum<TEnum, TValue> smartFlagEnum) =>
            smartFlagEnum._value;

        /// <summary>
        ///
        /// </summary>
        /// <param name="value"></param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator SmartFlagEnum<TEnum, TValue>(TValue value) =>
            FromValue(value).First();
    }
}
