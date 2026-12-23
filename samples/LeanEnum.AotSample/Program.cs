using System.Text.Json;
using System.Text.Json.Serialization;

var failures = 0;

Check("private nested abstract enum", "Assistant,Manager", Payroll.Names());
Check("enum without a static constructor", "One,Two", Join(Plain.List.Select(x => x.Name)));
Check("string values", "Blue,Red", Join(Color.List.Select(x => x.Name)));
Check("string value lookup", "Red", Attempt(() => Color.FromValue("#F00").Name));
Check("flag enum list", "Read,Write,Execute", Join(Access.List.Select(x => x.Name)));
Check("flag enum combination", "Read, Execute", Attempt(() => Access.FromValueToString(5)));
Check("lookup by System.Type", "Large,Small", Attempt(() => NamesOf(typeof(Size))));
Check("flag lookup by System.Type", "Up,Down", Attempt(() => NamesOf(typeof(Direction))));
Check("JSON write", """{"Color":"Red","Plain":2}""", Attempt(() =>
    JsonSerializer.Serialize(new Order { Color = Color.Red, Plain = Plain.Two }, SampleJsonContext.Default.Order)));
Check("JSON read", "Blue,One", Attempt(() =>
{
    var order = JsonSerializer.Deserialize("""{"Color":"Blue","Plain":1}""", SampleJsonContext.Default.Order)!;
    return $"{order.Color!.Name},{order.Plain!.Name}";
}));

Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} checks failed.");
return failures == 0 ? 0 : 1;

void Check(string what, string expected, string actual)
{
    var passed = expected == actual;
    if (!passed)
        failures++;

    Console.WriteLine($"{(passed ? "ok  " : "FAIL")} {what}: expected \"{expected}\", actual \"{actual}\"");
}

static string Join(IEnumerable<string> names) => string.Join(",", names);

static string NamesOf(Type type) =>
    type.TryGetValues(out var members) ? Join(members.Select(x => x.ToString()!)) : "not an enum";

static string Attempt(Func<string> read)
{
    try
    {
        return read();
    }
    catch (Exception exception)
    {
        return exception.GetType().ToString();
    }
}

internal static class Payroll
{
    public static string Names() => string.Join(",", EmployeeKind.List.Select(x => x.Name));

    private abstract class EmployeeKind : SmartEnum<EmployeeKind>
    {
        public static readonly EmployeeKind Manager = new ManagerKind();
        public static readonly EmployeeKind Assistant = new AssistantKind();

        private EmployeeKind(string name, int value) : base(name, value)
        {
        }

        private sealed class ManagerKind : EmployeeKind
        {
            public ManagerKind() : base("Manager", 1)
            {
            }
        }

        private sealed class AssistantKind : EmployeeKind
        {
            public AssistantKind() : base("Assistant", 2)
            {
            }
        }
    }
}

public sealed class Plain : SmartEnum<Plain>
{
    public static readonly Plain One = new("One", 1);
    public static readonly Plain Two = new("Two", 2);

    private Plain(string name, int value) : base(name, value)
    {
    }
}

public sealed class Color : SmartEnum<Color, string>
{
    public static readonly Color Red = new("Red", "#F00");
    public static readonly Color Blue = new("Blue", "#00F");

    private Color(string name, string value) : base(name, value)
    {
    }
}

public sealed class Access : SmartFlagEnum<Access>
{
    public static readonly Access Read = new("Read", 1);
    public static readonly Access Write = new("Write", 2);
    public static readonly Access Execute = new("Execute", 4);

    private Access(string name, int value) : base(name, value)
    {
    }
}

// Size and Direction are used only through typeof. No other code calls their members.
public sealed class Size : SmartEnum<Size>
{
    public static readonly Size Small = new("Small", 1);
    public static readonly Size Large = new("Large", 2);

    private Size(string name, int value) : base(name, value)
    {
    }
}

public sealed class Direction : SmartFlagEnum<Direction>
{
    public static readonly Direction Up = new("Up", 1);
    public static readonly Direction Down = new("Down", 2);

    private Direction(string name, int value) : base(name, value)
    {
    }
}

public sealed class Order
{
    [JsonConverter(typeof(SmartEnumNameConverter<Color, string>))]
    public Color? Color { get; set; }

    [JsonConverter(typeof(SmartEnumValueConverter<Plain, int>))]
    public Plain? Plain { get; set; }
}

[JsonSerializable(typeof(Order))]
internal sealed partial class SampleJsonContext : JsonSerializerContext
{
}
