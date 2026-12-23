#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;

namespace LeanEnum;

/// <summary>
/// Records the members of one smart enum while its static constructor runs, and then holds the lookup tables.
/// </summary>
/// <remarks>
/// Each table is built on first use and published with one reference write. Two threads can build the same table at the
/// same time, and both results are correct. A table that fails to build throws again on the next use.
/// </remarks>
internal abstract class MemberTable<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum> : SmartEnumType
    where TEnum : class, ISmartEnum
{
    private readonly object _gate = new();
    private List<TEnum>? _recorded = new();
    private TEnum[]? _members;
    private IReadOnlyList<string>? _names;
    private Dictionary<string, TEnum>? _byName;
    private Dictionary<string, TEnum>? _byNameIgnoreCase;

    private protected MemberTable(Type valueType, bool isFlag) : base(typeof(TEnum), valueType, isFlag)
    {
    }

    /// <summary>Gets the members in the order of <see cref="Sort"/>.</summary>
    public TEnum[] SortedMembers => _members ?? BuildMembers();

    public Dictionary<string, TEnum> ByName =>
        _byName ??= SortedMembers.ToDictionary(NameOf);

    public Dictionary<string, TEnum> ByNameIgnoreCase =>
        _byNameIgnoreCase ??= SortedMembers.ToDictionary(NameOf, StringComparer.OrdinalIgnoreCase);

    public override IReadOnlyList<string> Names =>
        _names ??= Array.AsReadOnly(Array.ConvertAll(SortedMembers, NameOf));

    /// <summary>Records a new instance. Instances that are created after the first lookup are not members.</summary>
    public void Record(object instance)
    {
        // A type can inherit from SmartEnum<Other>. Its instances are not members of Other.
        if (instance is not TEnum member)
            return;

        lock (_gate)
            _recorded?.Add(member);
    }

    protected abstract string NameOf(TEnum member);

    protected abstract IEnumerable<TEnum> Sort(IEnumerable<TEnum> members);

    [UnconditionalSuppressMessage("Trimming", "IL2059", Justification =
        "TEnum has DynamicallyAccessedMembers(NonPublicConstructors), which keeps its static constructor.")]
    private TEnum[] BuildMembers()
    {
        // Do not hold the lock here. Another thread can be in this static constructor and need the lock to record.
        RuntimeHelpers.RunClassConstructor(typeof(TEnum).TypeHandle);

        lock (_gate)
        {
            if (_members is null)
            {
                _members = Sort(_recorded!).ToArray();
                _recorded = null;
            }

            return _members;
        }
    }
}
