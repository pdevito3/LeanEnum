#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace LeanEnum;

internal sealed class SmartEnumTable<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue> : MemberTable<TEnum>
    where TEnum : SmartEnum<TEnum, TValue>
    where TValue : IEquatable<TValue>, IComparable<TValue>
{
    private ReadOnlyCollection<TEnum>? _list;
    private Dictionary<TValue, TEnum>? _byValue;

    public SmartEnumTable() : base(typeof(TValue), isFlag: false)
    {
    }

    public ReadOnlyCollection<TEnum> List => _list ??= Array.AsReadOnly(SortedMembers);

    public Dictionary<TValue, TEnum> ByValue => _byValue ??= BuildByValue();

    public override IReadOnlyList<ISmartEnum> Members => List;

    public override TResult Accept<TResult>(ISmartEnumVisitor<TResult> visitor) => visitor.Visit<TEnum, TValue>();

    protected override string NameOf(TEnum member) => member.Name;

    protected override IEnumerable<TEnum> Sort(IEnumerable<TEnum> members) => members.OrderBy(member => member.Name);

    private Dictionary<TValue, TEnum> BuildByValue()
    {
        var members = SortedMembers;
        var byValue = new Dictionary<TValue, TEnum>(members.Length, members.Length == 0 ? null : members[0].ValueComparer);
        foreach (var member in members)
        {
            // Members can share a value. The first one wins.
            if (member.Value is not null && !byValue.ContainsKey(member.Value))
                byValue.Add(member.Value, member);
        }

        return byValue;
    }
}
