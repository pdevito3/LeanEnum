namespace LeanEnum.UnitTests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using FluentAssertions;
    using Xunit;

    public class SmartEnumTypeTests
    {
        [Fact]
        public void DescribesSmartEnumThatNoOtherCodeHasUsed()
        {
            SmartEnumType.TryGet(typeof(OnlyUsedByType), out var type).Should().BeTrue();

            type.EnumType.Should().Be(typeof(OnlyUsedByType));
            type.ValueType.Should().Be(typeof(string));
            type.IsFlag.Should().BeFalse();
            type.Names.Should().Equal("One", "Two");
            type.Members.Should().Equal(OnlyUsedByType.One, OnlyUsedByType.Two);
        }

        [Fact]
        public void DescribesSmartFlagEnumThatNoOtherCodeHasUsed()
        {
            SmartEnumType.TryGet(typeof(FlagOnlyUsedByType), out var type).Should().BeTrue();

            type.IsFlag.Should().BeTrue();
            type.Names.Should().Equal("Two", "One");
        }

        [Fact]
        public void FindsBaseEnumOfDerivedType()
        {
            SmartEnumType.TryGet(typeof(DerivedTestEnumWithValues1), out var type).Should().BeTrue();

            type.EnumType.Should().Be(typeof(TestBaseEnumWithDerivedValues));
            type.Names.Should().Equal("A", "B", "C", "D");
        }

        [Theory]
        [InlineData(null)]
        [InlineData(typeof(string))]
        [InlineData(typeof(ISmartEnum))]
        [InlineData(typeof(SmartEnum<,>))]
        [InlineData(typeof(SmartEnum<>))]
        [InlineData(typeof(GenericEnum<>))]
        public void ReturnsFalseGivenOtherType(Type type)
        {
            SmartEnumType.TryGet(type, out var result).Should().BeFalse();

            result.Should().BeNull();
        }

        [Fact]
        public void AcceptGivesTypeArgumentsToVisitor()
        {
            SmartEnumType.TryGet(typeof(OnlyUsedByType), out var type);
            SmartEnumType.TryGet(typeof(FlagOnlyUsedByType), out var flagType);

            type.Accept(new TypeArguments()).Should().Equal(typeof(OnlyUsedByType), typeof(string));
            flagType.Accept(new TypeArguments()).Should().Equal(typeof(FlagOnlyUsedByType), typeof(int), typeof(SmartFlagEnum<,>));
        }

        private sealed class TypeArguments : ISmartEnumVisitor<Type[]>
        {
            Type[] ISmartEnumVisitor<Type[]>.Visit<TEnum, TValue>() =>
                new[] { typeof(TEnum), typeof(TValue) };

            Type[] ISmartEnumVisitor<Type[]>.VisitFlag<TEnum, TValue>() =>
                new[] { typeof(TEnum), typeof(TValue), typeof(SmartFlagEnum<,>) };
        }

        private sealed class OnlyUsedByType : SmartEnum<OnlyUsedByType, string>
        {
            public static readonly OnlyUsedByType Two = new OnlyUsedByType("Two", "2");
            public static readonly OnlyUsedByType One = new OnlyUsedByType("One", "1");

            private OnlyUsedByType(string name, string value) : base(name, value)
            {
            }
        }

        private sealed class FlagOnlyUsedByType : SmartFlagEnum<FlagOnlyUsedByType>
        {
            public static readonly FlagOnlyUsedByType One = new FlagOnlyUsedByType("One", 2);
            public static readonly FlagOnlyUsedByType Two = new FlagOnlyUsedByType("Two", 1);

            private FlagOnlyUsedByType(string name, int value) : base(name, value)
            {
            }
        }

        private sealed class GenericEnum<T> : SmartEnum<GenericEnum<T>>
        {
            private GenericEnum(string name, int value) : base(name, value)
            {
            }
        }
    }
}
