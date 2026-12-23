#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace LeanEnum;

internal sealed class SmartFlagEnumTable<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue> : MemberTable<TEnum>
    where TEnum : SmartFlagEnum<TEnum, TValue>
    where TValue : IEquatable<TValue>, IComparable<TValue>
{
    private ReadOnlyCollection<TEnum>? _list;
    private FlagSet? _flags;

    public SmartFlagEnumTable() : base(typeof(TValue), isFlag: true)
    {
    }

    /// <summary>Gets the members in value order. Throws if two members have the same name.</summary>
    public ReadOnlyCollection<TEnum> List => _list ??= Array.AsReadOnly(ByName.Values.ToArray());

    public override IReadOnlyList<ISmartEnum> Members => List;

    public override TResult Accept<TResult>(ISmartEnumVisitor<TResult> visitor) => visitor.VisitFlag<TEnum, TValue>();

    /// <summary>
    /// Gets the member that has exactly this value, or else the members whose flags are set in the value.
    /// </summary>
    /// <returns>
    /// <c>null</c> if the enum has no members, or if the value is higher than all flags together.
    /// A sequence with one <c>null</c> item if no flag is set.
    /// </returns>
    public IEnumerable<TEnum?>? Find(TValue value, int number)
    {
        var isEmpty = SortedMembers.Length == 0;
        if (number < -1 && (isEmpty || !SortedMembers[0].AllowNegativeInputValues))
            ThrowHelper.ThrowNegativeValueArgumentException<TEnum, TValue>(value);
        if (isEmpty)
            return null;

        _flags ??= new FlagSet(SortedMembers);
        return _flags.Find(value, number);
    }

    protected override string NameOf(TEnum member) => member.Name;

    protected override IEnumerable<TEnum> Sort(IEnumerable<TEnum> members) => members.OrderBy(member => member.Value);

    /// <summary>The members with their values as integers, checked once.</summary>
    private sealed class FlagSet
    {
        private readonly TEnum[] _members;
        private readonly int[] _numbers;

        // The indexes of the members that can be part of a combination: not zero, and the first one for each value.
        private readonly int[] _combinable;
        private readonly int _highestAllowed;
        private readonly TValue _allFlags;

        public FlagSet(TEnum[] members)
        {
            _members = members;
            _numbers = Array.ConvertAll(members, member => FlagValue.Parse(member.Value));

            var highestFlag = HighestFlag(_numbers);
            if (!members[0].AllowUnsafeFlagEnumValues)
                RequireConsecutivePowersOfTwo(_numbers, highestFlag);

            _highestAllowed = unchecked((highestFlag * 2) - 1);
            _allFlags = FlagValue.GetMax<TValue>();

            if (_numbers[0] < -1)
                ThrowHelper.ThrowContainsNegativeValueException<TEnum, TValue>();

            var seen = new HashSet<TEnum>();
            _combinable = Enumerable.Range(0, members.Length)
                .Where(index => _numbers[index] != 0 && seen.Add(members[index]))
                .ToArray();
        }

        public IEnumerable<TEnum?>? Find(TValue value, int number)
        {
            if (number == -1 || value.Equals(_allFlags))
            {
                // A member for "all" has the value -1, so it is the first one.
                return _numbers[0] == number
                    ? new[] { _members[0] }
                    : _members.Where((_, index) => _numbers[index] > 0).ToArray();
            }

            var exact = Array.IndexOf(_numbers, number);
            if (exact >= 0)
                return new[] { _members[exact] };

            if (number > _highestAllowed)
                return null;

            var result = new List<TEnum?>();
            for (var i = 0; i < _combinable.Length; i++)
            {
                var flag = _numbers[_combinable[i]];
                if ((number & flag) == flag)
                    result.Add(_members[_combinable[i]]);
            }

            if (result.Count == 0)
                result.Add(null);

            return result;
        }

        private static int HighestFlag(int[] numbers)
        {
            for (var i = numbers.Length - 1; i >= 0; i--)
            {
                if (IsPowerOfTwo(numbers[i]))
                    return numbers[i];
            }

            return numbers[numbers.Length - 1];
        }

        private static void RequireConsecutivePowersOfTwo(int[] numbers, int highestFlag)
        {
            var flag = Array.Find(numbers, IsPowerOfTwo);
            while (flag != highestFlag)
            {
                flag = unchecked(flag * 2);
                if (flag == 0 || Array.IndexOf(numbers, flag) < 0)
                    ThrowHelper.ThrowDoesNotContainPowerOfTwoValuesException<TEnum, TValue>();
            }
        }

        private static bool IsPowerOfTwo(int number) => number != 0 && (number & (number - 1)) == 0;
    }
}
