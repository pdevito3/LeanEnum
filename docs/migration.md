# Move from Ardalis.SmartEnum to LeanEnum

This guide lists each difference between Ardalis.SmartEnum 8.2.0 and LeanEnum. If it does not list a behavior, the two libraries should behave the same.

## Change the packages and namespaces

Replace each package reference and namespace. The type names, such as `SmartEnum<TEnum>`, stay the same.

| Before | After |
| --- | --- |
| `Ardalis.SmartEnum` | `LeanEnum` |
| `Ardalis.SmartEnum.<Package>` | `LeanEnum.<Package>` |
| `SmartEnum.EFCore` (namespace) | `LeanEnum.EFCore` |

The packages do not target .NET 6 or .NET 7. They target .NET 8, .NET 10, .NET 11 and .NET Standard 2.0. `LeanEnum.EFCore` uses EF Core 8 on .NET 8, EF Core 10 on .NET 10 and EF Core 11 on .NET 11.

## Declare each member in the enum

Upstream scanned assemblies for the members of an enum. In LeanEnum, the constructor registers each instance, and the first lookup runs the static constructor of the enum. These declarations give a different result, so an analyzer in the core package reports them as errors.

### LE001: a derived type declares members

A lookup does not run the static constructor of a derived type, so the members can be absent. Move the fields to the enum.

```csharp
// Before
public abstract class Shape : SmartEnum<Shape>
{
    protected Shape(string name, int value) : base(name, value) { }
}

public sealed class RoundShape : Shape
{
    public static readonly Shape Circle = new RoundShape("Circle", 1);

    private RoundShape(string name, int value) : base(name, value) { }
}

// After
public abstract class Shape : SmartEnum<Shape>
{
    public static readonly Shape Circle = new RoundShape("Circle", 1);

    protected Shape(string name, int value) : base(name, value) { }
}

public sealed class RoundShape : Shape
{
    internal RoundShape(string name, int value) : base(name, value) { }
}
```

### LE002: a static initializer looks up members too early

Upstream threw a `TypeInitializationException`. In LeanEnum, `List`, `FromName` and `FromValue` see only the members that already exist, and later lookups do not find the other members. Move the field below the last member.

```csharp
// Before
public static readonly Status Default = FromValue(1);
public static readonly Status Open = new Status("Open", 1);

// After
public static readonly Status Open = new Status("Open", 1);
public static readonly Status Default = FromValue(1);
```

### LE003: an instance is created in another place

Each instance that is created before the first lookup becomes a member. Upstream used only public static fields. An instance in a non-public field, in a static property or in a method can therefore enter `List`, or have the same name as a member and make the lookup throw. An instance that is created after the first lookup is not a member.

```csharp
// Before
public static Status Open { get; } = new Status("Open", 1);

// After
public static readonly Status Open = new Status("Open", 1);
```

If a method returns a copy of a member, create the copy with `CreateNonMember`:

```csharp
// Before
public static Status OpenWithNote(string note) => new Status("Open", 1, note);

// After
public static Status OpenWithNote(string note) => CreateNonMember(() => new Status("Open", 1, note));
```

A static constructor must assign each instance directly to a public static field. The forms `Open ??= new(...)`, `Open = _default = new(...)` and `(Open, Closed) = (new(...), new(...))` are also correct.

A factory method must be private and static. Only the initializers of public static fields, such assignments in the static constructor, and `CreateNonMember` can use it, for example `CreateNonMember(() => Create(note))` or `CreateNonMember(Create)`. The method must also return each instance that it creates. The result can be a branch of `?:`, `??` or a `switch` expression. An instance that the method stores in a variable, in a field or in a collection is an error, because it can enter `List`.

### What the rules do not find

- `LE002` follows calls to the methods, properties, constructors and conversions of the enum and its nested types. It does not follow:
  - a delegate, a local function, another operator, an instance field initializer or the override of a virtual method
  - the call of a base constructor that the code does not write, for example in `class Circle : Shape { }`
  - the static fields and the static constructor of a nested type
  - a method that a statement calls without a visible call: `GetEnumerator` in `foreach`, `Dispose` in `using`, and `Deconstruct`
  - a property setter in a deconstruction, or an assignment to a property that returns a reference
  - code in other types, such as a base class of the enum
- `LE002` does not find two enums whose static constructors use each other. Such enums can have an incomplete `List`.
- Neither rule sees `new T()` in a generic factory method. `LE002` does not know that it creates a member, and `LE003` accepts it in any place.
- `LE003` accepts each `new` of the enum in the initializer of a public static field. If the initializer creates two instances, both are members.
- `LE003` does not find a member field that gets two instances, for example one in its initializer and one in the static constructor. Both instances are members, so `List` also contains the first one.
- `LE003` does not check who calls a private factory method from a nested type that is a smart enum itself, or from a type in that nested enum.
- `LE003` does not find instances that reflection or a serializer creates.

## Replace the attributes with overrides

LeanEnum does not read attributes from the enum. Override a property instead. The library reads the property from one member, so return the same result for all members.

### Value comparer

`SmartEnumStringComparerAttribute` and `SmartEnumComparerAttribute<T>` are gone.

```csharp
// Before
[SmartEnumStringComparer(StringComparison.InvariantCultureIgnoreCase)]
public sealed class Color : SmartEnum<Color, string>
{
    // members and constructor
}

// After
public sealed class Color : SmartEnum<Color, string>
{
    // members and constructor

    protected override IEqualityComparer<string> ValueComparer => StringComparer.InvariantCultureIgnoreCase;
}
```

### Flag enum values

`AllowNegativeInputValuesAttribute` and `AllowUnsafeFlagEnumValuesAttribute` are gone.

```csharp
// Before
[AllowNegativeInputValues]
[AllowUnsafeFlagEnumValues]
public sealed class Access : SmartFlagEnum<Access>
{
    // members and constructor
}

// After
public sealed class Access : SmartFlagEnum<Access>
{
    // members and constructor

    protected override bool AllowNegativeInputValues => true;
    protected override bool AllowUnsafeFlagEnumValues => true;
}
```

### Dapper

`DbTypeAttribute`, `DoNotSetDbTypeAttribute`, `IgnoreCaseAttribute` and the `ConfigureFromCustomAttribute` methods are gone. Set `DbType` and `IgnoreCase` in a type handler. To replace `[DoNotSetDbType]`, set `DbType` to `null`.

```csharp
// Before
[IgnoreCase]
[DbType(DbType.AnsiString)]
public sealed class Status : DapperSmartEnumByName<Status>
{
    // members and constructor
}

// After
public sealed class StatusHandler : SmartEnumByNameTypeHandler<Status>
{
    public StatusHandler()
    {
        IgnoreCase = true;
        DbType = System.Data.DbType.AnsiString;
    }
}

public sealed class Status : DapperSmartEnum<Status, StatusHandler>
{
    // members and constructor
}
```

## Check code that uses these APIs

### Core

- `List` returns a read-only collection that is created once. For a `SmartFlagEnum`, upstream made a new list for each call. A cast to `List<TEnum>` now fails.
- If two public static fields refer to the same instance, `List` contains the instance once. Upstream listed it once for each field.
- The base class `SmartFlagEngine` is gone. Use the `FromValue` methods of `SmartFlagEnum`.
- `SmartEnumNameAttribute` also accepts a type that inherits from `SmartEnum<TEnum, TValue>` through another type. Upstream accepted only a direct base type.
- `CreateNonMember` is new on `SmartEnum` and `SmartFlagEnum`. It creates an instance that is not a member.
- `SmartEnumType` and `ISmartEnumVisitor<TResult>` are new. Use them in place of `MakeGenericType` when you know the enum only as a `System.Type`.

```csharp
// Before
var handlerType = typeof(SmartEnumByNameTypeHandler<,>).MakeGenericType(enumType, valueType);
var handler = (SqlMapper.ITypeHandler)Activator.CreateInstance(handlerType);

// After: TypeHandlerFactory implements ISmartEnumVisitor<SqlMapper.ITypeHandler>
SmartEnumType.TryGet(enumType, out var smartEnumType);
var handler = smartEnumType.Accept(new TypeHandlerFactory());
```

The [README](../README.md#working-with-a-systemtype) contains the full code of this visitor.

### SmartFlagEnum

- `TryFromValueToString` formats the result of `TryFromValue`. Upstream threw an exception for some values that `TryFromValue` accepts. An example is a combination that does not use consecutive flags.
- A lookup in a flag enum without members, or with only a zero member, does not throw because of the enum. It returns the result, or reports that the value was not found.
- An enum with a gap directly after zero, for example only 0 and 3, throws `SmartFlagEnumDoesNotContainPowerOfTwoValuesException`. Upstream did not return from the call.
- If a value matches the same name twice, `FromValueToString` separates the names with a comma, as it does for other names.
- `FromValue` throws `NotSupportedException` for a value type that is not a built-in number type or `char`. Upstream read the static `MaxValue` field of the type.

```csharp
// Read = 1, Write = 2, Execute = 4

// Before: throws SmartFlagEnumDoesNotContainPowerOfTwoValuesException
// After: returns true, and names is "Read, Execute"
Access.TryFromValueToString(5, out var names);
```

### EF Core

#### `ConfigureSmartEnum(ModelBuilder)` is gone

A call in `OnModelCreating` does not compile (`CS1929`). Upstream read the CLR properties of each entity type by reflection there. EF Core has no public API that gives the same list. Call the method in `ConfigureConventions`.

**Before you move the call, find each public smart enum property without a setter in your entity types, and name it in `OnModelCreating` with `.Property(...)`.** EF Core then reads and writes the column through the backing field or the constructor parameter. Do not name a computed property, such as `Status => Id > 1 ? Status.Open : Status.Closed`, because EF Core then throws an exception. If the name of the backing field does not match the property, also give the field with `.HasField("...")`. The instruction applies to each of these forms:

- `Status => _status`
- `Status { get; }`, also if a constructor parameter sets it
- `Status { get; } = Status.Open`

Treat each property that you do not name as silent data loss. EF Core leaves it out of the model and reports no error. It does not read the column, so the property keeps its initial value or `null`. An insert does not set the column, so a nullable column gets `NULL`. There is one exception: if each constructor of the entity needs the value, EF Core throws an `InvalidOperationException` when it builds the model. An entity that also has a parameterless constructor, which can be private, gets no error.

The `ModelBuilder` overload of upstream mapped these properties. EF Core itself does not, and neither does the `ModelConfigurationBuilder` overload, upstream or here.

```csharp
// Before
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.ConfigureSmartEnum();
}

// After
protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
{
    configurationBuilder.ConfigureSmartEnum();
}

protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    // public Status Status => _status; or public Status Status { get; }
    modelBuilder.Entity<Order>().Property(o => o.Status);
}
```

The column does not change. To check the move, run `dotnet ef migrations has-pending-model-changes`.

The `ModelBuilder` overload of upstream also mapped a property again after you excluded it with `Ignore()`. Now it stays excluded.

#### Your own conversion has priority

If you configure a converter class, a converter instance or two lambdas for a property or for the enum type, `ConfigureSmartEnum` keeps it, in any order. This does not apply to a call that gives only the provider type:

- `configurationBuilder.Properties<Status>().HaveConversion<string>()` has no effect and gives no error. The column still has the type of the value, for example `INTEGER`.
- `HasConversion<string>()` on a property throws an `InvalidOperationException` when EF Core builds the model.

To store the name, use a converter class such as `StatusNameConverter` below. Upstream replaced it with the conversion to the value in two cases:

- `configurationBuilder.Properties<Status>().HaveConversion<StatusNameConverter>()` before `configurationBuilder.ConfigureSmartEnum()`
- `HasConversion(...)` with a converter or lambdas on a property before `modelBuilder.ConfigureSmartEnum()`

In these cases, the database has the value, for example in an `int` column, and your conversion had no effect. LeanEnum uses your conversion, so it reads the existing numbers as names and writes names. Reads then fail, or the database rejects the type. Delete the conversion to keep the column, or migrate the column.

```csharp
// Before: the column contains 1. After: LeanEnum looks for a member with the name "1".
configurationBuilder.Properties<Status>().HaveConversion<StatusNameConverter>();
configurationBuilder.ConfigureSmartEnum();
```

#### Other changes

- The `ModelConfigurationBuilder` overload also finds properties of entity types that have no `DbSet` property.
- An unknown value in the database throws `SmartEnumNotFoundException`.

```csharp
// Before
catch (TargetInvocationException e) when (e.InnerException is SmartEnumNotFoundException)

// After
catch (SmartEnumNotFoundException)
```

### ASP.NET Core model binding

- An unknown name throws `SmartEnumNotFoundException`. Upstream threw a `TargetInvocationException` with this exception inside it, as in EF Core.

### MessagePack and Utf8Json

- The name resolvers and name formatters accept an enum with string values. Upstream threw a `TypeInitializationException`.
- The formatters no longer have the `struct` constraint on `TValue`. A value formatter for a type that it does not support, such as `string`, throws `ArgumentOutOfRangeException`.
- `LeanEnum.MessagePack` uses MessagePack 2.5.315 in place of 2.5.192.

## Add an attribute to generic code that you trim

The core package and `LeanEnum.SystemTextJson` have no trim or Native AOT warnings. If a generic method or type of yours calls static members of an enum and you publish it with trimming, add the attribute that keeps the static constructor.

```csharp
// Before
public static string[] NamesOf<TEnum>() where TEnum : SmartEnum<TEnum> =>
    SmartEnum<TEnum>.List.Select(x => x.Name).ToArray();

// After
public static string[] NamesOf<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructors)] TEnum>()
    where TEnum : SmartEnum<TEnum> =>
    SmartEnum<TEnum>.List.Select(x => x.Name).ToArray();
```

A `System.Type` parameter that you pass to `SmartEnumType.TryGet`, `TryGetValues` or `SmartEnumNameAttribute` needs `[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.NonPublicConstructorsWithInherited)]`. .NET 10 added this value. On .NET 8 and .NET 9, where the name does not compile, write `[DynamicallyAccessedMembers((DynamicallyAccessedMemberTypes)0x4004)]`. A `typeof(...)` argument needs nothing. The other packages get the type from a framework, so an app that uses them and publishes with trimming gets a warning.

For Native AOT, target .NET 10 or later. The compilers of earlier versions do not keep each static constructor, and they give no warning:

- .NET 9 loses a type in `[SmartEnumName(typeof(...))]` that inherits from the enum type, if no other code uses it.
- .NET 8 can give an empty `List`.

## Upstream tests that changed

LeanEnum runs the 431 upstream tests, except for the tests in this list.

Removed, because the API that they test is gone:

- `SmartEnumTypeHandlerTests.ConfigureFromCustomAttribute_SetsDbTypeToNull_GivenDoNotSetDbTypeAttribute`
- `SmartEnumTypeHandlerTests.ConfigureFromCustomAttribute_SetsDbTypeAccordingTo_GivenDbTypeAttribute`
- `SmartEnumTypeHandlerTests.ConfigureFromCustomAttribute_DoesNothing_GivenOtherAttribute`
- `SmartEnumByNameTypeHandlerTests.ConfigureFromCustomAttribute_SetsIgnoreCaseToTrue_GivenIgnoreCaseAttribute`

Removed, because they test a private field of Dapper that the other tests no longer read:

- `DapperSmartEnumTests.PrivateFieldAccessTests.AccessingTypeHandlersPrivateFieldWorks`
- `DapperSmartEnumTests.PrivateFieldAccessTests.AddingTypeHandlerChangesValueOfTypeHandlersPrivateField`

Removed, because `ConfigureSmartEnum(ModelBuilder)` is gone:

- `SmartEnumEFCoreDbTests.Test_WithOnModelCreatingApproach_SaveAndRetrieveData`

Renamed, and set the options in a type handler:

- `DapperSmartEnumTests.DbTypeAttributeSpecified` is now `HandlerSetsDbType`.
- `DapperSmartEnumTests.DoNotSetDbTypeAttributeSpecified` is now `HandlerDoesNotSetDbType`.
- `DapperSmartEnumTests.IgnoreCaseAttributeSpecified` is now `HandlerIgnoresCase`.

Changed test enums, with the same assertions:

- `CaseInsensitiveEnum`, `CaseSensitiveEnum`, `AllowNegativeAttributeTest` and `SmartTestAttributeUnsafeDoesNotContainPowOfTwoValues` override a property in place of an attribute.
- `TestBaseEnumWithDerivedValues` now declares the members of its derived types (`LE001`). `SmartEnumList.ReturnsAllBaseAndDerivedSmartEnums`, `SmartEnumStringFromValue.ReturnsDerivedEnumByValue` and `SmartEnumEFCoreDbTests` use it.

Changed to pass the build rule against `System.Reflection`, with the same assertions:

- `DapperSmartEnumTests.UsingByNameTypeHandler` and `UsingByValueTypeHandler` get the type handler from Dapper's public API.
- The not-found tests in `SmartEnumFromName`, `SmartEnumFromValue` and `SmartEnumStringFromValue`, and the tests in `SmartEnumDapperTests`, no longer use `Type.Name`.
