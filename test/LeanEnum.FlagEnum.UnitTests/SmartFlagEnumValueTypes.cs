using System;
using System.Linq;
using FluentAssertions;
using Xunit;

namespace LeanEnum.FlagEnum.UnitTests
{
    public class SmartFlagEnumValueTypes
    {
        [Fact]
        public void FindsFlagsForEachValueType()
        {
            Check<byte>(5);
            Check<short>(5);
            Check<int>(5);
            Check<long>(5);
            Check<uint>(5);
            Check<decimal>(5);
        }

        [Fact]
        public void MaxValueMeansAllFlags()
        {
            Flags<byte>.FromValue(byte.MaxValue).Should().Equal(Flags<byte>.One, Flags<byte>.Two, Flags<byte>.Four);
            Flags<short>.FromValue(short.MaxValue).Should().Equal(Flags<short>.One, Flags<short>.Two, Flags<short>.Four);
            Flags<int>.FromValue(int.MaxValue).Should().Equal(Flags<int>.One, Flags<int>.Two, Flags<int>.Four);
        }

        [Fact]
        public void TryFromValueToStringFormatsFlagsThatAreNotConsecutive()
        {
            Flags<int>.TryFromValueToString(5, out var names).Should().BeTrue();

            names.Should().Be("One, Four");
        }

        private static void Check<TValue>(TValue five)
            where TValue : IEquatable<TValue>, IComparable<TValue>
        {
            Flags<TValue>.FromValue(five).Should().Equal(Flags<TValue>.One, Flags<TValue>.Four);
            Flags<TValue>.FromValue(Flags<TValue>.Two.Value).Should().Equal(Flags<TValue>.Two);
        }

        private sealed class Flags<TValue> : SmartFlagEnum<Flags<TValue>, TValue>
            where TValue : IEquatable<TValue>, IComparable<TValue>
        {
            public static readonly Flags<TValue> One = new Flags<TValue>("One", 1);
            public static readonly Flags<TValue> Two = new Flags<TValue>("Two", 2);
            public static readonly Flags<TValue> Four = new Flags<TValue>("Four", 4);

            private Flags(string name, int value) : base(name, (TValue)Convert.ChangeType(value, typeof(TValue)))
            {
            }
        }
    }
}
