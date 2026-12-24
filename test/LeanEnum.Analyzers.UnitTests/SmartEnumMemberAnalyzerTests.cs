using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Xunit;

namespace LeanEnum.Analyzers.UnitTests;

public class SmartEnumMemberAnalyzerTests
{
    [Theory]
    [InlineData("""
        public abstract class Kind : SmartEnum<Kind>
        {
            public static readonly Kind A = new CaseA();
            public static readonly Kind B;
            static Kind() { B = new CaseB(); }
            private Kind(string name, int value) : base(name, value) { }
            private sealed class CaseA : Kind { public CaseA() : base("A", 1) { } }
            private sealed class CaseB : Kind { public CaseB() : base("B", 2) { } }
        }
        """)]
    [InlineData("""
        public sealed class Access : SmartFlagEnum<Access>
        {
            public static readonly Access Read = new("Read", 1);
            public static readonly Access Write = new("Write", 2);
            public static readonly Access Default = FromName("Read").First();
            public static readonly IReadOnlyCollection<Access> All = List;
            public static readonly Access Other = Write;
            private Access(string name, int value) : base(name, value) { }
        }
        """)]
    [InlineData("""
        public sealed class Color : SmartEnum<Color, string>
        {
            private static readonly Lazy<Color> Favorite = new(() => FromName("Red"));
            public static readonly Color Red = new("Red", "#F00");
            private Color(string name, string value) : base(name, value) { }
            public static Color GetFavorite() => FromValue("#F00");
        }
        """)]
    [InlineData("""
        public abstract class MyBase<TEnum> : SmartEnum<TEnum> where TEnum : MyBase<TEnum>
        {
            protected MyBase(string name, int value) : base(name, value) { }
        }
        public class Indirect : MyBase<Indirect>
        {
            public static readonly Indirect One = new("One", 1);
            protected Indirect(string name, int value) : base(name, value) { }
        }
        public class Derived : Indirect
        {
            private static readonly Indirect Cached = One;
            public Derived(string name, int value) : base(name, value) { }
        }
        """)]
    [InlineData("""
        public sealed class Uses
        {
            public static readonly Color Favorite = Color.FromName("Red");
            public Color Mine = Color.Red;
        }
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly int Count = Size.List.Count;
            public static readonly Color Red = new("Red", 1);
            private Color(string name, int value) : base(name, value) { }
        }
        public sealed class Size : SmartEnum<Size>
        {
            public static readonly Size Small = new("Small", 1);
            private Size(string name, int value) : base(name, value) { }
        }
        """)]
    public Task AcceptsReliableMembers(string source) => Verify(source);

    [Fact]
    public Task ReportsMemberInDerivedType() => Verify("""
        public class Kind : SmartEnum<Kind>
        {
            protected Kind(string name, int value) : base(name, value) { }
        }
        public class Derived : Kind
        {
            public static readonly Kind {|LE001:A|} = new Derived("A", 1);
            public static readonly Derived {|LE001:B|} = new("B", 2);
            private Derived(string name, int value) : base(name, value) { }
        }
        """);

    [Theory]
    [InlineData("""public static readonly int Count = {|LE002:List|}.Count;""", "")]
    [InlineData("""public static readonly Color Default = {|LE002:FromName("Red")|};""", "")]
    [InlineData("""public static readonly Color Default = {|LE002:FromValue(1)|};""", "")]
    [InlineData("""public static readonly bool Has = {|LE002:TryFromValue(1, out _)|};""", "")]
    [InlineData("""public static readonly Color Default = {|LE002:(Color)1|};""", "")]
    [InlineData("""public static Color Default { get; } = {|LE002:FromName("Red")|};""", "")]
    [InlineData("", """public static readonly Color Blue = new("Blue", {|LE002:List|}.Count);""")]
    [InlineData("", """
        public static readonly Color Blue;
        static Color() { _ = {|LE002:List|}; Blue = new("Blue", 2); }
        """)]
    public Task ReportsLookupBeforeLastMember(string before, string after) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            {{before}}
            public static readonly Color Red = new("Red", 1);
            {{after}}
            private Color(string name, int value) : base(name, value) { }
        }
        """);

    [Theory]
    [InlineData("""public static Color Get() => {|LE003:new Color("X", 2)|};""")]
    [InlineData("""public static Color Blue { get; } = {|LE003:new("Blue", 2)|};""")]
    [InlineData("""internal static readonly Color Blue = {|LE003:new("Blue", 2)|};""")]
    [InlineData("""public static readonly Color[] More = { {|LE003:new("Blue", 2)|} };""")]
    [InlineData("""public static readonly Lazy<Color> Blue = new(() => {|LE003:new("Blue", 2)|});""")]
    public Task ReportsInstanceInSmartEnum(string member) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            {{member}}
            private Color(string name, int value) : base(name, value) { }
        }
        """);

    [Fact]
    public Task ReportsInstanceInOtherType() => Verify("""
        public class Color : SmartEnum<Color>
        {
            public static Color Red;
            internal Color(string name, int value) : base(name, value) { }
        }
        public class Derived : Color
        {
            static Derived() { Red = {|LE003:new Derived()|}; }
            private Derived() : base("Red", 1) { }
        }
        public class Other
        {
            public static readonly Color Mine = {|LE003:new("Mine", 2)|};
        }
        """);

    [Theory]
    [InlineData("""public static Color Copy() => CreateNonMember(() => new Color("Red", 1));""")]
    [InlineData("""public static Color Copy() => CreateNonMember(() => { var copy = new Shade(); return copy; });""")]
    [InlineData("""public static readonly Color Copy = CreateNonMember(() => new Color("Red", 1));""")]
    [InlineData("""private static readonly Lazy<Color> Copy = new(() => CreateNonMember(() => Create("Red", 1)));""")]
    [InlineData("""public static readonly Color Blue = Create("Blue", 2);""")]
    [InlineData("""public static readonly Color Blue; static Color() { Blue = Create("Blue", 2); }""")]
    [InlineData("""public static readonly Color Blue; static Color() { Blue = DateTime.Now.Year > 1 ? new Shade() : new Color("Blue", 2); }""")]
    [InlineData("""public static readonly Color Blue; static Color() { Blue = Red ?? new Color("Blue", 2); }""")]
    [InlineData("""public static readonly Color Blue; static Color() { Blue = DateTime.Now.Year switch { 1 => new Shade(), _ => new Color("Blue", 2) }; }""")]
    [InlineData("""public static readonly Color Blue; static Color() { Blue = new Color("Blue", 2); _ = List; }""")]
    [InlineData("""public static readonly Color Default = Pick();""")]
    [InlineData("""public static readonly Color Default = First; private static Color First => Pick();""")]
    public Task AcceptsCodeAfterLastMember(string member) => Verify($$"""
        public class Color : SmartEnum<Color>
        {
            private static readonly Lazy<Color> Later = new(() => Pick());
            private static readonly Func<Color> Picker = Pick;
            public static readonly Color Red = Create("Red", 1);
            {{member}}
            private Color(string name, int value) : base(name, value) { }
            private static Color Create(string name, int value) => new(name, value);
            private static Color Pick() => FromName("Red");
            private sealed class Shade : Color { public Shade() : base("Shade", 3) { } }
        }
        """);

    [Theory]
    [InlineData("""(A, B) = (new("A", 1), new("B", 2));""")]
    [InlineData("""((A, _hidden), B) = ((new("A", 1), A), Create());""")]
    [InlineData("""(A, _hidden) = (new("A", 1), {|LE003:new("X", 3)|});""")]
    [InlineData("""A ??= new("A", 1);""")]
    [InlineData("""_hidden ??= {|LE003:new("X", 3)|};""")]
    [InlineData("""A = _hidden = new("A", 1);""")]
    [InlineData("""_hidden = A = new("A", 1);""")]
    [InlineData("""_hidden = _other = {|LE003:new("X", 3)|};""")]
    public Task FindsEachTargetOfAssignmentInStaticConstructor(string statement) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            public static Color A, B;
            private static Color _hidden, _other;
            static Color() { {{statement}} }
            private Color(string name, int value) : base(name, value) { }
            private static Color Create() => new("B", 2);
        }
        """);

    [Theory]
    [InlineData("", """new("Blue", 2)""")]
    [InlineData("""public static readonly Color Blue = Make();""", """new("Blue", 2)""")]
    [InlineData("""private static readonly Func<Color> Later = Make;""", """{|LE003:new("Blue", 2)|}""")]
    [InlineData("""private static readonly Color Hidden = Make();""", """{|LE003:new("Blue", 2)|}""")]
    [InlineData("""private static Color Run(Func<Color> factory) => factory(); public static Color Get() => Run(Make);""", """{|LE003:new("Blue", 2)|}""")]
    public Task AcceptsMethodGroupForCreateNonMember(string member, string creation) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            {{member}}
            public static Color Copy() => CreateNonMember(Make);
            private Color(string name, int value) : base(name, value) { }
            private static Color Make() => {{creation}};
        }
        """);

    [Theory]
    [InlineData("""private static Color Default = {|LE002:Pick()|};""")]
    [InlineData("""private static Color Default = {|LE002:PickNext()|};""")]
    [InlineData("""private static Color Default = {|LE002:Favorite|};""")]
    [InlineData("""private static int Default = {|LE002:Red.Next()|};""")]
    [InlineData("""private static Color Default = {|LE002:new Helper().Pick()|};""")]
    [InlineData("""private static Color Default = {|LE002:CreateNonMember(() => new Color("Red", 1))|};""")]
    [InlineData("""private static int Default = {|LE002:List|}.Count;""")]
    [InlineData("""private static int Default = {|LE002:Ticks|}++;""")]
    [InlineData("""private static int Default = {|LE002:Ticks|} += 1;""")]
    [InlineData("""private static int? Default = {|LE002:Rank|} ??= 1;""")]
    public Task ReportsIndirectLookupBeforeLastMember(string member) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = Create("Red", 1);
            {{member}}
            public static readonly Color Blue = Create("Blue", 2);
            private Color(string name, int value) : base(name, value) { }
            private static Color Favorite => PickNext();
            private static Color Create(string name, int value) => new(name, value);
            private static int Ticks { get => 1; set => _ = List; }
            private static int? Rank { get => 1; set => _ = List; }
            private static Color Pick() => FromName("Red");
            private static Color PickNext() => DateTime.Now.Year > 1 ? Pick() : PickNext();
            private int Next() => List.Count;
            private sealed class Helper { public Color Pick() => Color.Pick(); }
        }
        """);

    [Fact]
    public Task IgnoresNameof() => Verify("""
        public sealed class Color : SmartEnum<Color>
        {
            private static readonly string Key = nameof(List) + nameof(First.Name) + nameof(FromName);
            public static readonly Color Red = Create("Red", 1);
            private static Color First => FromValue(1);
            private Color(string name, int value) : base(name, value) { }
            private static Color Create(string name, int value)
            {
                if (value < 0) throw new ArgumentException(nameof(Create));
                return new(name, value);
            }
        }
        """);

    [Theory]
    [InlineData("Red.Reads", "= 1")]
    [InlineData("{|LE002:Red.Reads|}", "")]
    [InlineData("{|LE002:Red.Writes|}", "= 1")]
    [InlineData("Red.Writes", "")]
    public Task FollowsTheAccessorThatRuns(string property, string assignment) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            private static readonly int Default = {{property}} {{assignment}};
            public static readonly Color Blue = new("Blue", 2);
            private Color(string name, int value) : base(name, value) { }
            private int Reads { get => List.Count; set { } }
            private int Writes { get => 1; set => _ = List; }
        }
        """);

    [Fact]
    public Task ReportsLookupInConstructorOfMember() => Verify("""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = {|LE002:new Color("Red")|};
            private Color(string name) : this(name, List.Count) { }
            private Color(string name, int value) : base(name, value) { }
        }
        """);

    [Theory]
    [InlineData("""static Color() { var hidden = {|LE003:new Color("X", 2)|}; }""")]
    [InlineData("""static Color() { _ = {|LE003:new Color("X", 2)|}; }""")]
    [InlineData("""static Color() { Hidden = {|LE003:new Color("X", 2)|}; }""")]
    [InlineData("""static Color() { All.Add({|LE003:new Color("X", 2)|}); }""")]
    [InlineData("""static Color() { Tag.Public = {|LE003:new Color("X", 2)|}; }""")]
    public Task ReportsInstanceThatStaticConstructorDoesNotAssignToMember(string constructor) => Verify($$"""
        public class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            private static readonly List<Color> All = new();
            private static readonly Color Hidden;
            {{constructor}}
            private Color(string name, int value) : base(name, value) { }
        }
        public static class Tag { public static Color Public; }
        """);

    [Theory]
    [InlineData("private", """public static Color Get() => Create("X", 2);""")]
    [InlineData("private", """private static readonly Color Hidden = Create("X", 2);""")]
    [InlineData("private", """private static readonly Func<string, int, Color> Later = Create;""")]
    [InlineData("private", """private static readonly Lazy<Color> Later = new(() => Create("X", 2));""")]
    [InlineData("private", """static Color() { Create("X", 2); }""")]
    [InlineData("private", """private static class Helper { public static Color Get() => Create("X", 2); }""")]
    [InlineData("internal", "")]
    public Task ReportsFactoryMethodWithOtherCallers(string accessibility, string member) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = Create("Red", 1);
            {{member}}
            private Color(string name, int value) : base(name, value) { }
            {{accessibility}} static Color Create(string name, int value) => {|LE003:new(name, value)|};
        }
        """);

    [Theory]
    [InlineData("""{ if (value < 0) throw new ArgumentException(name); return new(name, value); }""")]
    [InlineData("""=> value > 1 ? new Color(name, value) : new Shade();""")]
    [InlineData("""=> value switch { 1 => new Color(name, value), _ => new Shade() };""")]
    [InlineData("""{ _hidden ??= {|LE003:new Color("None", 0)|}; return new(name, value); }""")]
    [InlineData("""{ Extra.Add({|LE003:new Color(name, 9)|}); return new(name, value); }""")]
    [InlineData("""{ var hidden = {|LE003:new Color("None", 0)|}; return new(name, value); }""")]
    [InlineData("""{ _ = {|LE003:new Color("None", 0)|}; return new(name, value); }""")]
    [InlineData("""{ Func<Color> later = () => {|LE003:new Color("None", 0)|}; return new(name, value); }""")]
    [InlineData("""=> new(name, {|LE003:new Color("None", 0)|}.Value);""")]
    [InlineData("""=> {|LE003:new Color("None", 0)|} switch { _ => new(name, value) };""")]
    public Task AcceptsOnlyTheResultOfFactoryMethod(string body) => Verify($$"""
        public class Color : SmartEnum<Color>
        {
            private static readonly List<Color> Extra = new();
            private static Color _hidden;
            public static readonly Color Red = Create("Red", 1);
            private Color(string name, int value) : base(name, value) { }
            private static Color Create(string name, int value) {{body}}
            private sealed class Shade : Color { public Shade() : base("Shade", 3) { } }
        }
        """);

    [Theory]
    [InlineData("""static Color() { Blue = (Box){|LE003:new Color("X", 9)|}; }""")]
    [InlineData("""static Color() { Blue += {|LE003:new Color("X", 9)|}; }""")]
    [InlineData("""public static readonly Color Green = Make().First(); private static IEnumerable<Color> Make() { yield return {|LE003:new Color("X", 9)|}; }""")]
    [InlineData("""static Color() { {|CS8132:(Red, Blue) = (new("Red", 1), new Color("Blue", 2), {|LE003:new Color("X", 9)|})|}; }""")]
    public Task ReportsInstanceThatIsNotTheAssignedValue(string code) => Verify($$"""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            public static readonly Color Blue;
            {{code}}
            internal Color(string name, int value) : base(name, value) { }
            public static Color operator +(Color left, Color right) => Red;
        }
        public sealed class Box
        {
            public static implicit operator Box(Color color) => new();
            public static implicit operator Color(Box box) => Color.Red;
        }
        """);

    [Fact]
    public Task ReportsFactoryMethodInOtherType() => Verify("""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            internal Color(string name, int value) : base(name, value) { }
        }
        public static class Other
        {
            private static Color Create() => {|LE003:new("X", 9)|};
        }
        """);

    [Fact]
    public Task ReportsInstanceOfOtherEnum() => Verify("""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", {|LE003:new Size("Hidden", 9)|});
            public static Color Copy() => CreateNonMember(() => new Color("Red", {|LE003:new Size("Hidden", 9)|}));
            private static Color Create() => new("Blue", {|LE003:new Size("Hidden", 9)|});
            public static readonly Color Blue = Create();
            private Color(string name, Size size) : base(name, size.Value) { }
        }
        public sealed class Size : SmartEnum<Size>
        {
            public static readonly Size Small = new("Small", 1);
            internal Size(string name, int value) : base(name, value) { }
        }
        """);

    [Fact]
    public Task ReportsInstanceThatExistsBeforeCreateNonMember() => Verify("""
        public sealed class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            private Color(string name, int value) : base(name, value) { }
            public static Color Copy()
            {
                var copy = {|LE003:new Color("Red", 1)|};
                return CreateNonMember(() => copy);
            }
        }
        """);

    [Fact]
    public Task FollowsDeclarationOrderOfPartialTypes() => Verify(
        """
        public sealed partial class Color : SmartEnum<Color>
        {
            public static readonly Color Red = new("Red", 1);
            private Color(string name, int value) : base(name, value) { }
        }
        """,
        "public sealed partial class Color { public static readonly int Count = List.Count; }");

    private static Task Verify(params string[] sources)
    {
        var test = new CSharpAnalyzerTest<SmartEnumMemberAnalyzer, DefaultVerifier>
        {
            ReferenceAssemblies = ReferenceAssemblies.NetStandard.NetStandard20,
        };
        test.TestState.AdditionalReferences.Add(typeof(ISmartEnum).Assembly);
        test.TestState.Sources.Add("""
            global using System;
            global using System.Collections.Generic;
            global using System.Linq;
            global using LeanEnum;
            """);
        foreach (var source in sources)
            test.TestState.Sources.Add(source);

        return test.RunAsync();
    }
}
