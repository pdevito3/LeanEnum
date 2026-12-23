using System.Diagnostics;
using System.Text.Json;

// Prints one "metric<TAB>value" row per measurement. run.sh runs both libraries in turn and aggregates the rows.

// Startup: the first use of three enums in a cold process.
Startup("first List, first enum (us)", () => Status.List.Count, 10);
Startup("first List, second enum (us)", () => Priority.List.Count, 10);
Startup("first FromValue, flag enum (us)", () => Access.FromValue(5).Count(), 2);

string[] names = { "One", "Five", "Ten" };
string[] upperNames = { "ONE", "FIVE", "TEN" };
int[] values = { 1, 5, 10 };
var statusConverter = new SmartEnumConverter<Status, int>().ConvertFromProvider;
var statuses = new Status[] { Status.Two, Status.Three, Status.Ten };
var nameOptions = new JsonSerializerOptions { Converters = { new SmartEnumNameConverter<Status, int>() } };
var valueOptions = new JsonSerializerOptions { Converters = { new SmartEnumValueConverter<Status, int>() } };

Operation("FromName", i => Status.FromName(names[i % 3]).Value, i => values[i % 3]);
Operation("FromName, ignore case", i => Status.FromName(upperNames[i % 3], true).Value, i => values[i % 3]);
Operation("TryFromName", i => Status.TryFromName(names[i % 3], out var x) ? x.Value : -1, i => values[i % 3]);
Operation("FromValue", i => Status.FromValue(values[i % 3]).Value, i => values[i % 3]);
Operation("List.Count", i => Status.List.Count, i => 10);
Operation("When(params).Then", i =>
{
    var matched = 0;
    Status.Ten.When(statuses).Then(() => matched = 1).Default(() => matched = 2);
    return matched;
}, i => 1);
Operation("flag List.Count", i => Access.List.Count, i => 4);
Operation("flag FromName, 2 names", i => Sum(Access.FromName("Read, Execute")), i => 5);
Operation("flag FromValue, 2 flags", i => Sum(Access.FromValue(5)), i => 5);
Operation("flag FromValueToString", i => Access.FromValueToString(5).Length, i => 13);
Operation("flag DeserializeValue", i => Access.DeserializeValue(4).Value, i => 4);
Operation("EF Core value to enum", i => ((Status)statusConverter(values[i % 3])!).Value, i => values[i % 3]);
Operation("JSON write name", i => JsonSerializer.SerializeToUtf8Bytes(Status.Ten, nameOptions).Length, i => 5);
Operation("JSON read name", i => JsonSerializer.Deserialize<Status>("\"Ten\""u8, nameOptions)!.Value, i => 10);
Operation("JSON write value", i => JsonSerializer.SerializeToUtf8Bytes(Status.Ten, valueOptions).Length, i => 2);
Operation("JSON read value", i => JsonSerializer.Deserialize<Status>("10"u8, valueOptions)!.Value, i => 10);

static int Sum(IEnumerable<Access> flags)
{
    var sum = 0;
    foreach (var flag in flags)
        sum += flag.Value;
    return sum;
}

static void Startup(string metric, Func<int> first, int expected)
{
    var start = Stopwatch.GetTimestamp();
    var actual = first();
    var elapsed = Stopwatch.GetElapsedTime(start);
    Require(metric, expected, actual);
    Console.WriteLine($"{metric}\t{elapsed.TotalMicroseconds:F1}");
}

// Warms the operation up until the JIT has optimized it, then reports the fastest of five rounds of about 20 ms.
static void Operation(string metric, Func<int, int> operation, Func<int, int> expected)
{
    var iterations = 1;
    for (var warmup = Stopwatch.StartNew(); warmup.ElapsedMilliseconds < 300; Thread.Sleep(5))
    {
        var elapsed = Measure(iterations, out _);
        if (elapsed.TotalMilliseconds < 20)
            iterations *= 2;
    }

    var best = double.MaxValue;
    var allocated = 0L;
    for (var round = 0; round < 5; round++)
        best = Math.Min(best, Measure(iterations, out allocated).TotalNanoseconds / iterations);

    Console.WriteLine($"{metric} (ns)\t{best:F2}");
    Console.WriteLine($"{metric} (B)\t{(double)allocated / iterations:F0}");

    TimeSpan Measure(int count, out long bytes)
    {
        var sum = 0L;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var i = 0; i < count; i++)
            sum += operation(i);
        var elapsed = Stopwatch.GetElapsedTime(start);
        bytes = GC.GetAllocatedBytesForCurrentThread() - before;

        for (var i = 0; i < count; i++)
            sum -= expected(i);
        if (sum != 0)
            throw new InvalidOperationException($"{metric}: wrong result");
        return elapsed;
    }
}

static void Require(string metric, int expected, int actual)
{
    if (expected != actual)
        throw new InvalidOperationException($"{metric}: expected {expected}, actual {actual}");
}

public sealed class Status : SmartEnum<Status>
{
    public static readonly Status One = new("One", 1);
    public static readonly Status Two = new("Two", 2);
    public static readonly Status Three = new("Three", 3);
    public static readonly Status Four = new("Four", 4);
    public static readonly Status Five = new("Five", 5);
    public static readonly Status Six = new("Six", 6);
    public static readonly Status Seven = new("Seven", 7);
    public static readonly Status Eight = new("Eight", 8);
    public static readonly Status Nine = new("Nine", 9);
    public static readonly Status Ten = new("Ten", 10);

    private Status(string name, int value) : base(name, value)
    {
    }
}

public sealed class Priority : SmartEnum<Priority>
{
    public static readonly Priority P1 = new("P1", 1);
    public static readonly Priority P2 = new("P2", 2);
    public static readonly Priority P3 = new("P3", 3);
    public static readonly Priority P4 = new("P4", 4);
    public static readonly Priority P5 = new("P5", 5);
    public static readonly Priority P6 = new("P6", 6);
    public static readonly Priority P7 = new("P7", 7);
    public static readonly Priority P8 = new("P8", 8);
    public static readonly Priority P9 = new("P9", 9);
    public static readonly Priority P10 = new("P10", 10);

    private Priority(string name, int value) : base(name, value)
    {
    }
}

public sealed class Access : SmartFlagEnum<Access>
{
    public static readonly Access Read = new("Read", 1);
    public static readonly Access Write = new("Write", 2);
    public static readonly Access Execute = new("Execute", 4);
    public static readonly Access Delete = new("Delete", 8);

    private Access(string name, int value) : base(name, value)
    {
    }
}
