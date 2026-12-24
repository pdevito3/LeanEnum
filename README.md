# LeanEnum

LeanEnum is an independent fork of [Ardalis.SmartEnum](https://github.com/ardalis/SmartEnum) 8.2.0. It is not affiliated with or endorsed by the upstream project.

The type names and most of the API are the same. These are the main differences:

- The library does not use reflection to find enum members or to create converters and formatters.
- The core package and `LeanEnum.SystemTextJson` work with trimming, and with Native AOT in an app that targets .NET 10 or later.
- `SmartFlagEnum` lookups and the EF Core converter are faster and allocate less memory. See [Performance](#performance).
- An analyzer reports enum declarations that the library cannot support. See [Declaration rules](#declaration-rules).

To move from Ardalis.SmartEnum, see the [migration guide](docs/migration.md).

## Table Of Contents

- [Table Of Contents](#table-of-contents)
- [SmartEnum](#smart-enum)
- [Performance](#performance)
- [Install](#install)
  * [Target frameworks](#target-frameworks)
- [Usage](#usage)
  * [Declaration rules](#declaration-rules)
  * [Instances that are not members](#instances-that-are-not-members)
  * [List](#list)
  * [FromName()](#fromname)
  * [FromValue()](#fromvalue)
  * [ToString()](#tostring)
  * [Switch](#switch)
  * [SmartFlagEnum](#smartflagenum)
  * [Setting SmartFlagEnum Values](#setting-smartflagenum-values)
  * [Usage - (SmartFlagEnum)](#usage---smartflagenum)
  * [FromName()](#fromname-1)
  * [FromValue()](#fromvalue-1)
  * [FromValueToString()](#fromvaluetostring)
  * [BitWiseOrOperator](#bitwiseoroperator)
  * [Working with a System.Type](#working-with-a-systemtype)
  * [Persisting with EF Core 2.1 or higher](#persisting-with-ef-core-21-or-higher)
  * [Using LeanEnum.EFCore](#using-leanenumefcore)
  * [AutoFixture support](#autofixture-support)
  * [Json support](#json-support)
  * [Dapper support](#dapper-support)
  * [DapperSmartEnum](#dappersmartenum)
  * [Case Insensitive String Enum](#case-insensitive-string-enum)
  * [Name Validation Attribute](#name-validation-attribute)
  * [References](#references)

# Smart Enum

An implementation of a [type-safe object-oriented alternative](https://codeblog.jonskeet.uk/2006/01/05/classenum/) to [C# enum](https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/keywords/enum).

# Performance

This table compares LeanEnum 1.0.0 with Ardalis.SmartEnum 8.2.0 on .NET 10:

| Operation | Ardalis.SmartEnum | LeanEnum | Speedup |
|---|---|---|---|
| `SmartFlagEnum.FromValue`, 2 flags | 50,750 ns, 20,205 B | 39 ns, 88 B | more than 1,000x |
| `SmartFlagEnum.DeserializeValue` | 18,219 ns, 9,080 B | 3.7 ns, 0 B | more than 4,000x |
| `SmartFlagEnum.FromValueToString` | 72,383 ns, 20,462 B | 96 ns, 208 B | more than 200x |
| `SmartFlagEnum.List.Count` | 31 ns, 112 B | 4.7 ns, 0 B | about 6x |
| EF Core, database value to enum | 144 ns, 208 B | 13 ns, 24 B | about 10x |
| First `List` of an enum, after the first enum in the process | 673 µs | 389 µs | about 1.7x |

Ardalis.SmartEnum finds the members of a flag enum again, by reflection, on each of these calls. LeanEnum records each member when its constructor runs, builds the lookup tables one time, and then reads them.

These operations have no measurable difference, because both libraries read a cached table:

- `FromName`, `TryFromName`, `FromValue` and `List` of a `SmartEnum`
- JSON reads and writes with `System.Text.Json`

The first lookup in a process also has no clear difference, because its time varies too much between runs.

The values are medians of 10 runs for each library, in alternate order, on an Apple M1 Max. Other programs used the computer at the same time, so the times are approximate. The speedups are rounded down, and two separate measurements support them. To measure on your computer, run [`benchmarks/LeanEnum.Comparison/run.sh`](benchmarks/LeanEnum.Comparison/run.sh).

# Install

The framework is provided as a set of NuGet packages. In many cases you'll only need the base package, but if you need serialization and/or ORM support there are many implementation-specific packages available to assist.

To install the minimum requirements:

```
Install-Package LeanEnum
```

To install support for serialization, AutoFixture, EF Core, Model Binding, or Dapper select the lines that apply:

```
Install-Package LeanEnum.AutoFixture
Install-Package LeanEnum.JsonNet
Install-Package LeanEnum.SystemTextJson
Install-Package LeanEnum.Utf8Json
Install-Package LeanEnum.MessagePack
Install-Package LeanEnum.ProtoBufNet
Install-Package LeanEnum.EFCore
Install-Package LeanEnum.ModelBinding
Install-Package LeanEnum.Dapper
Install-Package LeanEnum.GuardClauses
```

## Target frameworks

The packages target .NET 8, .NET 10, .NET 11 and .NET Standard 2.0. `LeanEnum.EFCore` targets .NET 8 (EF Core 8), .NET 10 (EF Core 10) and .NET 11 (EF Core 11).

## Usage

Define your smart enum by inheriting from `SmartEnum<TEnum>` where `TEnum` is the type you're declaring. For [example](/test/LeanEnum.UnitTests/TestEnum.cs):

```csharp
using LeanEnum;

public sealed class TestEnum : SmartEnum<TestEnum>
{
    public static readonly TestEnum One = new TestEnum(nameof(One), 1);
    public static readonly TestEnum Two = new TestEnum(nameof(Two), 2);
    public static readonly TestEnum Three = new TestEnum(nameof(Three), 3);

    private TestEnum(string name, int value) : base(name, value)
    {
    }
}
```

The default value type is `int` but it can be set using the second generic argument `TValue`.
The string alias can also be set explicitly, where spaces are allowed.

```csharp
using LeanEnum;

public sealed class TestEnum : SmartEnum<TestEnum, ushort>
{
    public static readonly TestEnum One = new TestEnum("A string!", 1);
    public static readonly TestEnum Two = new TestEnum("Another string!", 2);
    public static readonly TestEnum Three = new TestEnum("Yet another string!", 3);

    private TestEnum(string name, ushort value) : base(name, value)
    {
    }
}
```

Just like regular `enum`, more than one string can be assigned to the same value but only one value can be assigned to a string:

```csharp
using LeanEnum;

public sealed class TestEnum : SmartEnum<TestEnum>
{
    public static readonly TestEnum One = new TestEnum(nameof(One), 1);
    public static readonly TestEnum Two = new TestEnum(nameof(Two), 2);
    public static readonly TestEnum Three = new TestEnum(nameof(Three), 3);
    public static readonly TestEnum AnotherThree = new TestEnum(nameof(AnotherThree), 3);
    // public static TestEnum Three = new TestEnum(nameof(Three), 4); -> throws exception

    private TestEnum(string name, int value) : base(name, value)
    {
    }
}
```

In this case, `TestEnum.FromValue(3)` will return the first instance found, either `TestEnum.Three` or `TestEnum.AnotherThree`. No order should be assumed.

The `Value` content is used when comparing two smart enums, while `Name` is ignored:

```csharp
TestEnum.One.Equals(TestEnum.One); // returns true
TestEnum.One.Equals(TestEnum.Three); // returns false
TestEnum.Three.Equals(TestEnum.AnotherThree); // returns true
```

Inheritance can be used to add "behavior" to a smart enum.

This example adds a `BonusSize` property, avoiding the use of the `switch` typically used with regular enums:

```csharp
using LeanEnum;

public abstract class EmployeeType : SmartEnum<EmployeeType>
{
    public static readonly EmployeeType Manager = new ManagerType();
    public static readonly EmployeeType Assistant = new AssistantType();

    private EmployeeType(string name, int value) : base(name, value)
    {
    }

    public abstract decimal BonusSize { get; }

    private sealed class ManagerType : EmployeeType
    {
        public ManagerType() : base("Manager", 1) {}

        public override decimal BonusSize => 10_000m;
    }

    private sealed class AssistantType : EmployeeType
    {
        public AssistantType() : base("Assistant", 2) {}

        public override decimal BonusSize => 1_000m;
    }
}
```

You can take this a step further and use the `ManagerType` and associated `BonusSize` property in a parent class like so:

```csharp
public class Manager
{
    private ManagerType _managerType { get; set; }
    public string Type
    {
        get => _managerType.Name;
        set
        {
            if (!ManagerType.TryFromName(value, true, out var parsed))
            {
                throw new Exception($"Invalid manager type of '{value}'");
            }
            _managerType = parsed;
        }
    }

    public string BonusSize
    {
        get => _managerType.BonusSize();
        set => _bonusSize_ = value;
    }
}
```

This other example implements a *state machine*. The method `CanTransitionTo()` returns `true` if it's allowed to transition from current state to `next`; otherwise returns `false`.

```csharp
using LeanEnum;

public abstract class ReservationStatus : SmartEnum<ReservationStatus>
{
    public static readonly ReservationStatus New = new NewStatus();
    public static readonly ReservationStatus Accepted = new AcceptedStatus();
    public static readonly ReservationStatus Paid = new PaidStatus();
    public static readonly ReservationStatus Cancelled = new CancelledStatus();

    private ReservationStatus(string name, int value) : base(name, value)
    {
    }

    public abstract bool CanTransitionTo(ReservationStatus next);

    private sealed class NewStatus: ReservationStatus
    {
        public NewStatus() : base("New", 0)
        {
        }

        public override bool CanTransitionTo(ReservationStatus next) =>
            next == ReservationStatus.Accepted || next == ReservationStatus.Cancelled;
    }

    private sealed class AcceptedStatus: ReservationStatus
    {
        public AcceptedStatus() : base("Accepted", 1)
        {
        }

        public override bool CanTransitionTo(ReservationStatus next) =>
            next == ReservationStatus.Paid || next == ReservationStatus.Cancelled;
    }

    private sealed class PaidStatus: ReservationStatus
    {
        public PaidStatus() : base("Paid", 2)
        {
        }

        public override bool CanTransitionTo(ReservationStatus next) =>
            next == ReservationStatus.Cancelled;
    }

    private sealed class CancelledStatus: ReservationStatus
    {
        public CancelledStatus() : base("Cancelled", 3)
        {
        }

        public override bool CanTransitionTo(ReservationStatus next) =>
            false;
    }
}
```

### Declaration rules

An enum registers each member in its constructor, and the first lookup runs the static constructor of the enum. For this reason, declare each member as a `public static readonly` field of the enum type itself. The core package contains an analyzer that reports other declarations as errors:

| Rule | Error |
| --- | --- |
| `LE001` | A type derived from the enum declares a public static member of the enum. A lookup does not run the static constructor of the derived type, so the member can be absent. Declare the field in the enum, as `EmployeeType` does above. |
| `LE002` | A static initializer looks up members before all of them exist, directly or through other code of the enum. Move the field below the last member. |
| `LE003` | An instance is created in another place than the initializer of a public static field of its enum. An instance that is created before the first lookup becomes a member. An instance that is created later does not. |

`LE003` also permits these places:

- The static constructor of the enum, if it assigns the instance directly to a public static field.
- A private static method of the enum, if only these initializers and assignments call it.
- A lambda that you pass to `CreateNonMember`.

The [migration guide](docs/migration.md#what-the-rules-do-not-find) lists the cases that the rules do not find.

### Instances that are not members

A static method can return a configured copy of a member. Create the copy with `CreateNonMember`, so that it does not become a member:

```csharp
public class Comparison : SmartEnum<Comparison>
{
    public static readonly Comparison EqualTo = new Comparison("==", 1, ignoreCase: false);
    public static readonly Comparison NotEqualTo = new Comparison("!=", 2, ignoreCase: false);

    private Comparison(string name, int value, bool ignoreCase) : base(name, value) =>
        IgnoreCase = ignoreCase;

    public bool IgnoreCase { get; }

    public static Comparison EqualToIgnoreCase() =>
        CreateNonMember(() => new Comparison("==", 1, ignoreCase: true));
}
```

`CreateNonMember` completes the list of members before it calls the lambda. `List` contains two members, and `FromName("==")` returns `Comparison.EqualTo`. The copy is equal to that member, because equality compares the values.

### List

You can list all of the available options using the enum's static `List` property:

```csharp
foreach (var option in TestEnum.List)
    Console.WriteLine(option.Name);
```

`List` returns an `IReadOnlyCollection` so you can use the `Count` property to efficiently get the number of available options.

```csharp
var count = TestEnum.List.Count;
```

### FromName()

Access an instance of an enum by matching a string to its `Name` property:

```csharp
var myEnum = TestEnum.FromName("One");
```

Exception `SmartEnumNotFoundException` is thrown when name is not found. Alternatively, you can use `TryFromName` that returns `false` when name is not found:

```csharp
if (TestEnum.TryFromName("One", out var myEnum))
{
    // use myEnum here
}
```

Both methods have a `ignoreCase` parameter (the default is case sensitive).

### FromValue()

Access an instance of an enum by matching its value:

```csharp
var myEnum = TestEnum.FromValue(1);
```

Exception `SmartEnumNotFoundException` is thrown when value is not found. Alternatively, you can use `TryFromValue` that returns `false` when value is not found:

```csharp
if (TestEnum.TryFromValue(1, out var myEnum))
{
    // use myEnum here
}
```

### ToString()

Display an enum using the `ToString()` override:

```csharp
Console.WriteLine(TestEnum.One); // One
```

### Switch

Given an instance of a TestEnum, switch depending on value:

```csharp
switch(testEnumVar.Name)
{
    case nameof(TestEnum.One):
        ...
        break;
    case nameof(TestEnum.Two):
        ...
        break;
    case nameof(TestEnum.Three):
        ...
        break;
    default:
        ...
        break;
}
```

Using pattern matching:

```csharp
switch(testEnumVar)
{
    case null:
        ...
        break;
    case var e when e.Equals(TestEnum.One):
        ...
        break;
    case var e when e.Equals(TestEnum.Two):
        ...
        break;
    case var e when e.Equals(TestEnum.Three):
        ...
        break;
    default:
        ...
        break;
}
```
Because of the limitations of pattern matching SmartEnum also provides a fluent interface to help create clean code:

```csharp
testEnumVar
    .When(TestEnum.One).Then(() => ... )
    .When(TestEnum.Two).Then(() => ... )
    .When(TestEnum.Three).Then(() => ... )
    .Default( ... );
```

N.B. For performance critical code the fluent interface carries some overhead that you may wish to avoid. See the available [benchmarks](benchmarks/LeanEnum.Benchmarks) code for your use case.

### SmartFlagEnum

Support has been added for a `Flag` functionality.
This feature is similar to the behaviour seen when applying the `[Flag]` attribute to Enums in the .NET Framework
All methods available on the `SmartFlagEnum` class return an `IEnumerable<SmartFlagEnum>` with one or more values depending on the value provided/method called.
Some Functionality is shared with the original SmartEnum class, listed below are the variations.

### Setting SmartFlagEnum Values

When setting the values for a `SmartFlagEnum` It is imperative to provide values as powers of two.  If at least one value is not set as power of two or two or more power of two values are provided inconsecutively (eg: 1, 2, no four!, 8) a `SmartFlagEnumDoesNotContainPowerOfTwoValuesException` will be thrown.

```csharp
public class SmartFlagTestEnum : SmartFlagEnum<SmartFlagTestEnum>
    {
        public static readonly SmartFlagTestEnum None = new SmartFlagTestEnum(nameof(None), 0);
        public static readonly SmartFlagTestEnum Card = new SmartFlagTestEnum(nameof(Card), 1);
        public static readonly SmartFlagTestEnum Cash = new SmartFlagTestEnum(nameof(Cash), 2);
        public static readonly SmartFlagTestEnum Bpay = new SmartFlagTestEnum(nameof(Bpay), 4);
        public static readonly SmartFlagTestEnum Paypal = new SmartFlagTestEnum(nameof(Paypal), 8);
        public static readonly SmartFlagTestEnum BankTransfer = new SmartFlagTestEnum(nameof(BankTransfer), 16);

        public SmartFlagTestEnum(string name, int value) : base(name, value)
        {
        }
    }
```

This behaviour can be disabled by overriding `AllowUnsafeFlagEnumValues` in the smart enum class.  Note: If power of two values are not provided the SmarFlagEnum will not behave as expected!

```csharp
public class SmartFlagTestEnum : SmartFlagEnum<SmartFlagTestEnum>
    {
        protected override bool AllowUnsafeFlagEnumValues => true;

        public static readonly SmartFlagTestEnum None = new SmartFlagTestEnum(nameof(None), 0);
        public static readonly SmartFlagTestEnum Card = new SmartFlagTestEnum(nameof(Card), 1);
        public static readonly SmartFlagTestEnum Cash = new SmartFlagTestEnum(nameof(Cash), 2);
        public static readonly SmartFlagTestEnum Bpay = new SmartFlagTestEnum(nameof(Bpay), 4);
        public static readonly SmartFlagTestEnum Paypal = new SmartFlagTestEnum(nameof(Paypal), 8);
        public static readonly SmartFlagTestEnum BankTransfer = new SmartFlagTestEnum(nameof(BankTransfer), 16);

        public SmartFlagTestEnum(string name, int value) : base(name, value)
        {
        }
    }
```

`Combination` values can be provided explicitly and will be returned in place of the multiple flag values that would have been returned from the `FromValue()` method.

```csharp
public class SmartFlagTestEnum : SmartFlagEnum<SmartFlagTestEnum>
    {
        public static readonly SmartFlagTestEnum None = new SmartFlagTestEnum(nameof(None), 0);
        public static readonly SmartFlagTestEnum Card = new SmartFlagTestEnum(nameof(Card), 1);
        public static readonly SmartFlagTestEnum Cash = new SmartFlagTestEnum(nameof(Cash), 2);
        public static readonly SmartFlagTestEnum CardAndCash = new SmartFlagTestEnum(nameof(CardAndCash), 3); -- Explicit `Combination` value
        public static readonly SmartFlagTestEnum Bpay = new SmartFlagTestEnum(nameof(Bpay), 4);
        public static readonly SmartFlagTestEnum Paypal = new SmartFlagTestEnum(nameof(Paypal), 8);
        public static readonly SmartFlagTestEnum BankTransfer = new SmartFlagTestEnum(nameof(BankTransfer), 16);

        public SmartFlagTestEnum(string name, int value) : base(name, value)
        {
        }
    }
```

These explicit values can be provided above the highest allowable flag value without consequence, however attempting to access a value that is higher than the maximum flag value that has not explicitly been provided (for example 4) will cause a `SmartEnumNotFoundException` to be thrown.

```csharp
public class SmartFlagTestEnum : SmartFlagEnum<SmartFlagTestEnum>
    {
        public static readonly SmartFlagTestEnum None = new SmartFlagTestEnum(nameof(None), 0);
        public static readonly SmartFlagTestEnum Card = new SmartFlagTestEnum(nameof(Card), 1);
        public static readonly SmartFlagTestEnum Cash = new SmartFlagTestEnum(nameof(Cash), 2);
        public static readonly SmartFlagTestEnum AfterPay = new SmartFlagTestEnum(nameof(AfterPay), 5);

        public SmartFlagTestEnum(string name, int value) : base(name, value)
        {
        }
    }

    var myFlagEnums = FromValue(3) -- Works!
    -and-
    var myFlagEnums = FromValue(5) -- Works!
    -but-
    Var myFlagEnums = FromValue(4) -- will throw an exception :(
```

A Negative One (-1) value may be provided as an `All` value. When a value of -1 is passed into any of the `FromValue()` methods an IEnumerable containing all values (excluding 0) will be returned.
If an explicit `Combination` value exists with a value of -1 this will be returned instead.

```csharp
public class SmartFlagTestEnum : SmartFlagEnum<SmartFlagTestEnum>
    {
        public static readonly SmartFlagTestEnum All = new SmartFlagTestEnum(nameof(All), -1);
        public static readonly SmartFlagTestEnum None = new SmartFlagTestEnum(nameof(None), 0);
        public static readonly SmartFlagTestEnum Card = new SmartFlagTestEnum(nameof(Card), 1);
        public static readonly SmartFlagTestEnum Cash = new SmartFlagTestEnum(nameof(Cash), 2);
        public static readonly SmartFlagTestEnum Bpay = new SmartFlagTestEnum(nameof(Bpay), 4);
        public static readonly SmartFlagTestEnum Paypal = new SmartFlagTestEnum(nameof(Paypal), 8);
        public static readonly SmartFlagTestEnum BankTransfer = new SmartFlagTestEnum(nameof(BankTransfer), 16);

        public SmartFlagTestEnum(string name, int value) : base(name, value)
        {
        }
    }
```

### Usage - (SmartFlagEnum)

```csharp
public abstract class EmployeeType : SmartFlagEnum<EmployeeType>
    {
        public static readonly EmployeeType Director = new DirectorType();
        public static readonly EmployeeType Manager = new ManagerType();
        public static readonly EmployeeType Assistant = new AssistantType();

        private EmployeeType(string name, int value) : base(name, value)
        {
        }

        public abstract decimal BonusSize { get; }

        private sealed class DirectorType : EmployeeType
        {
            public DirectorType() : base("Director", 1) { }

            public override decimal BonusSize => 100_000m;
        }

        private sealed class ManagerType : EmployeeType
        {
            public ManagerType() : base("Manager", 2) { }

            public override decimal BonusSize => 10_000m;
        }

        private sealed class AssistantType : EmployeeType
        {
            public AssistantType() : base("Assistant", 4) { }

            public override decimal BonusSize => 1_000m;
        }
    }

    public class SmartFlagEnumUsageExample
    {
        public void UseSmartFlagEnumOne()
        {
            var result = EmployeeType.FromValue(3).ToList();

            var outputString = "";
            foreach (var employeeType in result)
            {
                outputString += $"{employeeType.Name} earns ${employeeType.BonusSize} bonus this year.\n";
            }

                => "Director earns $100000 bonus this year.\n"
                   "Manager earns $10000 bonus this year.\n"
        }

        public void UseSmartFlagEnumTwo()
        {
            EmployeeType.FromValueToString(-1)
                => "Director, Manager, Assistant"
        }

        public void UseSmartFlagEnumTwo()
        {
            EmployeeType.FromValueToString(EmployeeType.Assistant | EmployeeType.Director)
                => "Director, Assistant"
        }
    }

```

### FromName()

Access an `IEnumerable` of enum instances by matching a string containing one or more enum names seperated by commas to its `Names` property:

```csharp
var myFlagEnums = TestFlagEnum.FromName("One, Two");
```

Exception `SmartEnumNotFoundException` is thrown when no names are found. Alternatively, you can use `TryFromName` that returns `false` when no names are found:

```csharp
if (TestFlagEnum.TryFromName("One, Two", out var myFlagEnums))
{
    // use myFlagEnums here
}
```

Both methods have a `ignoreCase` parameter (the default is case sensitive).

### FromValue()

Access an `IEnumerable` of enum instances by matching a value:

```csharp
var myFlagEnums = TestFlagEnum.FromValue(3);
```

Exception `SmartEnumNotFoundException` is thrown when no values are found. Alternatively, you can use `TryFromValue` that returns `false` when values are not found:

```csharp
if (TestFlagEnum.TryFromValue(3, out var myFlagEnums))
{
    // use myFlagEnums here
}
```

Note: Negative values other than (-1) passed into this method will cause a `NegativeValueArgumentException` to be thrown, this behaviour can be disabled by overriding `AllowNegativeInputValues` in the desired `SmartFlagEnum` class.

```csharp
public class SmartFlagTestEnum : SmartFlagEnum<SmartFlagTestEnum>
    {
        protected override bool AllowNegativeInputValues => true;

        public static readonly SmartFlagTestEnum None = new SmartFlagTestEnum(nameof(None), 0);
        public static readonly SmartFlagTestEnum Card = new SmartFlagTestEnum(nameof(Card), 1);

        public SmartFlagTestEnum(string name, int value) : base(name, value)
        {
        }
    }
```

Note: `FromValue()` will accept any input that can be succesfully parsed as an integer.  If an invalid value is supplied it will throw an `InvalidFlagEnumValueParseException`.

### FromValueToString()

Return a string representation of a series of enum instances name's:

```csharp
var myFlagEnumString = TestFlagEnum.FromValueToString(3);
```

Exception `SmartEnumNotFoundException` is thrown when no values are found. Alternatively, you can use `TryFromValueToString` that returns `false` when values are not found:

```csharp
if (TestFlagEnum.TryFromValueToString(3, out var myFlagEnumsAsString))
{
    // use myFlagEnumsAsString here
}
```

Note: Negative values other than (-1) passed into this method will cause a `NegativeValueArgumentException` to be thrown, this behaviour can be disabled by overriding `AllowNegativeInputValues` in the desired `SmartFlagEnum` class.

### BitWiseOrOperator

The `FromValue()` methods allow the Or ( | ) operator to be used to `add` enum values together and provide multiple values at once.

```csharp
var myFlagEnums = TestFlagEnum.FromValue(TestFlagEnum.One | TestFlagEnum.Two);
```

This will only work where the type of the `SmartFlagEnum` has been specified as `Int32` or else can be explicitly cast as an `Int32`.

```csharp
var myFlagEnums = TestFlagEnumDecimal.FromValue((int)TestFlagEnum.One | (int)TestFlagEnum.Two);
```

### Working with a System.Type

When the enum is known only as a `System.Type`, use `SmartEnumType`. `Members` and `Names` have the same order as `List`.

```csharp
if (SmartEnumType.TryGet(typeof(TestEnum), out var smartEnumType))
{
    foreach (var name in smartEnumType.Names)
        Console.WriteLine(name);
}
```

To create a generic type for the enum, pass an `ISmartEnumVisitor<TResult>` to `Accept`. The library calls `Visit<TEnum, TValue>()` with the type arguments of the enum, or `VisitFlag<TEnum, TValue>()` for a `SmartFlagEnum`. This example creates a Dapper type handler:

```csharp
public sealed class TypeHandlerFactory : ISmartEnumVisitor<SqlMapper.ITypeHandler>
{
    public SqlMapper.ITypeHandler Visit<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue> =>
        new SmartEnumByNameTypeHandler<TEnum, TValue>();

    public SqlMapper.ITypeHandler VisitFlag<
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum, TValue>()
        where TEnum : SmartFlagEnum<TEnum, TValue>
        where TValue : IEquatable<TValue>, IComparable<TValue> =>
        throw new NotSupportedException();
}

SqlMapper.ITypeHandler handler = smartEnumType.Accept(new TypeHandlerFactory());
```

A generic method of your own that calls a static method such as `List` needs the same `DynamicallyAccessedMembers` attribute on `TEnum` when you publish with trimming or Native AOT.

### Persisting with EF Core 2.1 or higher

EF Core 2.1 introduced [value conversions](https://docs.microsoft.com/en-us/ef/core/modeling/value-conversions) which can be used to map SmartEnum types to simple database types. For example, given an entity named `Policy` with a property `PolicyStatus` that is a SmartEnum, you could use the following code to persist just the value to the database:

```csharp
protected override void OnModelCreating(ModelBuilder builder)
{
    base.OnModelCreating(builder);

    builder.Entity<Policy>()
        .Property(p => p.PolicyStatus)
        .HasConversion(
            p => p.Value,
            p => PolicyStatus.FromValue(p));
}
```

Remember, you need to implement your own parameterless constructor to make it works with db context. See [#103 issue](https://github.com/ardalis/SmartEnum/issues/103).

#### Using LeanEnum.EFCore

EF Core 6 introduced pre-convention model configuration which allows value conversions to be configured for specific types within a model. If you have installed `LeanEnum.EFCore` it is sufficient to add the following line at the beginning of the `ConfigureConventions` method:

```csharp
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    configurationBuilder.ConfigureSmartEnum();

    ...
}
```

EF Core does not map a property without a setter by default, so `ConfigureSmartEnum` does not see it. Name the property in `OnModelCreating`. EF Core then uses the backing field or the constructor, and the converter applies:

```csharp
public class Policy
{
    private PolicyStatus _status = PolicyStatus.Draft;

    public int Id { get; set; }
    public PolicyStatus Status => _status;
}

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Policy>().Property(p => p.Status);
}
```

A converter class, a converter instance or two lambdas that you configure for a property or for the enum type have priority over `ConfigureSmartEnum`, in any order. A call that gives only the provider type, such as `HaveConversion<string>()`, does not. Properties that you exclude with `[NotMapped]` or `Ignore()` are not mapped.

## AutoFixture support

New instance of a `SmartEnum` should not be created. Instead, references to the existing ones should always be used. [AutoFixture](https://github.com/AutoFixture/AutoFixture) by default doesn't know how to do this. The `LeanEnum.AutoFixture` package includes a specimen builder for `SmartEnum`. Simply add the customization to the `IFixture` builder:

```csharp
var fixture = new Fixture()
    .Customize(new SmartEnumCustomization());

var smartEnum = fixture.Create<TestEnum>();
```

## Json support

When serializing a `SmartEnum` to JSON, only one of the properties (`Value` or `Name`) should be used. 

### Json<span></span>.Net
[Json.NET](https://www.newtonsoft.com/json) by default doesn't know how to do this. The `LeanEnum.JsonNet` package includes a couple of converters to achieve this. Simply use the attribute [JsonConverterAttribute](https://www.newtonsoft.com/json/help/html/T_Newtonsoft_Json_JsonConverter.htm) to assign one of the converters to the `SmartEnum` to be de/serialized:

### System<span></span>.Text<span></span>.Json
[System.Text.Json](https://learn.microsoft.com/en-us/dotnet/api/system.text.json?view=net-8.0) by default doesn't know how to do this. The `LeanEnum.SystemTextJson` package includes a couple of converters to achieve this. Simply use the attribute [JsonConverterAttribute](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.serialization.jsonconverterattribute?view=net-8.0) to assign one of the converters to the `SmartEnum` to be de/serialized:

```csharp
public class TestClass
{
    [JsonConverter(typeof(SmartEnumNameConverter<TestEnum,int>))]
    public TestEnum Property { get; set; }
}
```

uses the `Name`:

```json
{
  "Property": "One"
}
```

While this:

```csharp
public class TestClass
{
    [JsonConverter(typeof(SmartEnumValueConverter<TestEnum,int>))]
    public TestEnum Property { get; set; }
}
```

uses the `Value`:

```json
{
  "Property": 1
}
```

Note: The SmartFlagEnum works identically to the SmartEnum when being Serialized and Deserialized.

## Dapper support

To enable Dapper support for `SmartEnum` values, add a `SmartEnumTypeHandler` to `SqlMapper` for the
given `SmartEnum` type. There are two inheritors of `SmartEnumTypeHandler`:
`SmartEnumByNameTypeHandler`, which maps the Name of a `SmartEnum` to a database column, and
`SmartEnumByValueTypeHandler`, which maps the Value of a `SmartEnum` to a database column.

```csharp
// Maps the name of TestEnum objects (e.g. "One", "Two", or "Three") to a database column.
SqlMapper.AddTypeHandler(typeof(TestEnum), new SmartEnumByNameTypeHandler<TestEnum>());
```

```csharp
// Maps the value of TestEnum objects (e.g. 1, 2, or 3) to a database column.
SqlMapper.AddTypeHandler(typeof(TestEnum), new SmartEnumByValueTypeHandler<TestEnum>());
```

### DapperSmartEnum

To avoid needing to explicitly register a `SmartEnum` type with Dapper, it can be done automatically
by inheriting from `DapperSmartEnumByName` or `DapperSmartEnumByValue` instead of from `SmartEnum`.

```csharp
public class TestEnumByName : DapperSmartEnumByName<TestEnumByName>
{
    public static readonly TestEnumByName One = new TestEnumByName(1);
    public static readonly TestEnumByName Two = new TestEnumByName(2);
    public static readonly TestEnumByName Three = new TestEnumByName(3);

    protected TestEnumByName(int value, [CallerMemberName] string name = null) : base(name, value)
    {
    }
}
```

```csharp
public class TestEnumByValue : DapperSmartEnumByValue<TestEnumByValue>
{
    public static readonly TestEnumByValue One = new TestEnumByValue(1);
    public static readonly TestEnumByValue Two = new TestEnumByValue(2);
    public static readonly TestEnumByValue Three = new TestEnumByValue(3);

    protected TestEnumByValue(int value, [CallerMemberName] string name = null) : base(name, value)
    {
    }
}
```

To configure the type handler, derive a class from `SmartEnumByNameTypeHandler` or `SmartEnumByValueTypeHandler`, set
its properties in the constructor, and pass the class to `DapperSmartEnum`:

- `DbType` is the `DbType` that parameters get. If it is `null`, the handler does not set the `DbType` of parameters.
- `IgnoreCase` specifies that database values do not need to match the case of a SmartEnum Name. Only
  `SmartEnumByNameTypeHandler` has this property.

```csharp
public class TestEnumHandler : SmartEnumByNameTypeHandler<TestEnum>
{
    public TestEnumHandler()
    {
        DbType = System.Data.DbType.AnsiString;
        IgnoreCase = true;
    }
}

public class TestEnum : DapperSmartEnum<TestEnum, TestEnumHandler>
{
    public static readonly TestEnum One = new TestEnum(1);
    public static readonly TestEnum Two = new TestEnum(2);

    protected TestEnum(int value, [CallerMemberName] string name = null) : base(name, value)
    {
    }
}
```

### Case Insensitive String Enum

When creating enums of strings, the default behaviour of SmartEnum is to compare the strings with a case sensitive comparer.
To use a different equality comparer for the enum values, for example a case insensitive one, override `ValueComparer`:

```csharp
public class CaseInsensitiveEnum : SmartEnum<CaseInsensitiveEnum, string>
{
    protected CaseInsensitiveEnum(string name, string value) : base(name, value) { }

    protected override IEqualityComparer<string> ValueComparer => StringComparer.InvariantCultureIgnoreCase;

    public static CaseInsensitiveEnum One = new CaseInsensitiveEnum("One", "one");
    public static CaseInsensitiveEnum Two = new CaseInsensitiveEnum("Two", "two");
}

var e1 = CaseInsensitiveEnum.FromValue("ONE");
var e2 = CaseInsensitiveEnum.FromValue("one");

//e1 is equal to e2
```
## Name Validation Attribute
The DataAnnotations ValidationAttribute `SmartEnumNameAttribute` allows you to validate your models, mandating that when provided a value it must be matching the name of a given `SmartEnum`. This attribute allows `null` values (use `[Required]` to disallow nulls).

In addition to specifying the `SmartEnum` to match, you may also pass additional parameters:
- `allowCaseInsensitiveMatch` (default `false`)
- `errorMessage` (default `"{0} must be one of: {1}"`): A format string to customize the error
  - `{0}` is the name of the property being validated
  - `{1}` is the comma-separated list of valid `SmartEnum` names

### Example of Name Validation Attribute
```csharp
public sealed class ExampleSmartEnum : SmartEnum<ExampleSmartEnum>
{
    public static readonly ExampleSmartEnum Foo = new ExampleSmartEnum(nameof(Foo), 1);
    public static readonly ExampleSmartEnum Bar = new ExampleSmartEnum(nameof(Bar), 2);
    
    private ExampleSmartEnum(string name, int value) : base(name, value) { }
}

public class ExampleModel
{
    [Required]
    [SmartEnumName(typeof(ExampleSmartEnum)]
    public string MyExample { get; set; } // must be "Foo" or "Bar"
    
    [SmartEnumName(typeof(ExampleSmartEnum), allowCaseInsensitiveMatch: true)]
    public string CaseInsensitiveExample { get; set; } // "Foo", "foo", etc. allowed; null also allowed here
}
```

## References

- [Listing Strongly Typed Enums...)](https://ardalis.com/listing-strongly-typed-enum-options-in-c)
- [Enum Alternatives in C#](https://ardalis.com/enum-alternatives-in-c)
- [Smarter Enumerations (podcast episode)](http://www.weeklydevtips.com/014)
- [Persisting a Smart Enum with Entity Framework Core](https://blog.nimblepros.com/blogs/persisting-a-smart-enum-with-entity-framework-core/)
