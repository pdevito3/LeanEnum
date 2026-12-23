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
